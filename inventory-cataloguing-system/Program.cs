/*
* FILE : Program.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* Application entry point. Configures services, security middleware, and the HTTP request pipeline.
*
* Security controls applied here:
*   A01 – Broken Access Control  : Role-based authorization policy enforced at middleware level
*   A05 – Security Misconfiguration : HSTS, HTTPS redirection, strict cookie policy,
*                                     security response headers (CSP, X-Frame-Options, etc.)
*   A07 – Authentication Failures   : 8-hour sliding cookie expiry, HttpOnly, Secure, SameSite=Strict
*   A09 – Logging & Monitoring      : Structured logging via ILogger<T> throughout all services
*/

using inventory_cataloguing_system.Constants;
using inventory_cataloguing_system.Database;
using inventory_cataloguing_system.Services;
using inventory_cataloguing_system.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

public class Program
{
    public static void Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        // Database:
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                builder.Configuration.GetConnectionString("DefaultConnection")));

        // Cookie Authentication:
        // A07 mitigation: HttpOnly flag prevents JS access to the auth cookie.
        // Secure flag ensures the cookie is only sent over HTTPS.
        // SameSite=Strict prevents CSRF via cross-origin cookie leakage.
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.LogoutPath = "/Account/Logout";
                options.AccessDeniedPath = "/Account/AccessDenied";
                options.Cookie.Name = AppConstants.AUTH_COOKIE_NAME;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict;
                options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.Always;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = true;
            });

        // Authorization
        // A01 mitigation: role-based policies so [Authorize(Roles = "Admin")] works.
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminOnly", policy =>
                policy.RequireRole(AppConstants.ROLE_ADMIN));
        });

        // File upload size limit (global)
        // Individual endpoints also use [RequestSizeLimit] for defence in depth.
        builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
        {
            options.MultipartBodyLengthLimit = AppConstants.MAX_UPLOAD_SIZE_BYTES + 65536; // +64 KB overhead
        });

        // IMemoryCache — singleton, used for credential stuffing + API rate limiting windows
        builder.Services.AddMemoryCache();

        // DI Services
        builder.Services.AddScoped<IAuditLogService, AuditLogService>();
        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<IResidenceService, ResidenceService>();
        builder.Services.AddScoped<IRoomService, RoomService>();
        builder.Services.AddScoped<IItemService, ItemService>();
        builder.Services.AddScoped<IFileUploadService, FileUploadService>();

        // MVC + API
        builder.Services.AddControllersWithViews();

        WebApplication app = builder.Build();

        // Exception handling
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            // A05 mitigation: HSTS header tells browsers to upgrade HTTP→HTTPS for 30 days
            app.UseHsts();
        }

        // Security response headers
        // A05 mitigation: applied to every response before content is sent.
        app.Use(async (context, next) =>
        {
            // Prevents the page being embedded in iframes (clickjacking defence)
            context.Response.Headers.Append("X-Frame-Options", "DENY");

            // Prevents MIME-type sniffing (stops browsers guessing content types)
            context.Response.Headers.Append("X-Content-Type-Options", "nosniff");

            // Limits information sent in the Referer header to same-origin only
            context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");

            // Content Security Policy — restricts where scripts/styles/images can load from.
            // 'self' allows same-origin resources only. unsafe-inline needed for Bootstrap validation scripts.
            context.Response.Headers.Append("Content-Security-Policy",
                "default-src 'self'; " +
                "script-src 'self' 'unsafe-inline'; " +
                "style-src 'self' 'unsafe-inline'; " +
                "img-src 'self' data:; " +
                "font-src 'self'; " +
                "frame-ancestors 'none';");

            // Disables browser features that are not needed (reduces attack surface)
            context.Response.Headers.Append("Permissions-Policy",
                "camera=(), microphone=(), geolocation=(), payment=()");

            await next();
        });

        // ── API Rate Limiting Middleware ──────────────────────────────────────────
        // Fixed window: max API_RATE_LIMIT_PER_MINUTE requests per IP per minute on /api/ routes.
        // Exceeding the limit returns 429 Too Many Requests and logs a RATE_LIMIT audit event.
        // Mitigates automated scraping, brute-force via API, and DDoS amplification (OWASP A09).
        //
        // Implementation notes:
        //   • int[] is a reference type — GetOrCreate stores a shared pointer, so we mutate
        //     the array in-place under a lock instead of calling cache.Set (which would reset
        //     the TTL on every request, turning the fixed window into a rolling window).
        //   • lock(counter) is cheap (no contention on typical traffic) and makes the
        //     read-increment-write atomic (prevents two concurrent requests both reading N
        //     and both writing N+1, effectively halving the limit).
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                IMemoryCache rateLimitCache = context.RequestServices.GetRequiredService<IMemoryCache>();
                string clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                string rateLimitKey = $"ratelimit:{clientIp}";

                // int[] as ref-type wrapper: TTL set only on creation (fixed window).
                int[] counter = rateLimitCache.GetOrCreate(rateLimitKey, entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);
                    return new int[] { 0 };
                })!;

                int requestCount;
                lock (counter)
                {
                    counter[0]++;
                    requestCount = counter[0];
                }

                if (requestCount > AppConstants.API_RATE_LIMIT_PER_MINUTE)
                {
                    ILogger<Program> rateLimitLogger =
                        context.RequestServices.GetRequiredService<ILogger<Program>>();

                    rateLimitLogger.LogWarning(
                        "API rate limit exceeded — IP:{Ip} Requests:{Count} Path:{Path}",
                        clientIp, requestCount, context.Request.Path);

                    // Write to audit DB only for authenticated users (FK constraint requires valid UserId)
                    if (context.User.Identity?.IsAuthenticated == true)
                    {
                        string? userIdStr = context.User.FindFirst(AppConstants.CLAIM_USER_ID)?.Value;
                        if (int.TryParse(userIdStr, out int rateLimitUserId))
                        {
                            using IServiceScope scope = context.RequestServices.CreateScope();
                            IAuditLogService auditSvc =
                                scope.ServiceProvider.GetRequiredService<IAuditLogService>();
                            await auditSvc.writeLog(
                                rateLimitUserId,
                                AppConstants.TABLE_USERS,
                                rateLimitUserId,
                                AppConstants.AUDIT_RATE_LIMIT,
                                new { Ip = clientIp, RequestCount = requestCount, Path = context.Request.Path.ToString() },
                                clientIp,
                                context.Request.Headers["User-Agent"].ToString());
                        }
                    }

                    context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    context.Response.Headers.Append("Retry-After", "60");
                    await context.Response.WriteAsJsonAsync(new { error = "Rate limit exceeded. Try again in 60 seconds." });
                    return;
                }
            }

            await next();
        });

        // ── Input Probe Detection Middleware ──────────────────────────────────────
        // Scans query string values for common SQL injection and XSS reconnaissance patterns.
        // A single hit does not block the request (EF Core already prevents injection),
        // but it IS logged — repeated probes from the same user indicate active reconnaissance.
        // Mitigates OWASP A03 reconnaissance and satisfies A09 monitoring requirements.
        app.Use(async (context, next) =>
        {
            // Only scan authenticated requests — need a valid UserId for the audit record
            if (context.User.Identity?.IsAuthenticated == true &&
                context.Request.QueryString.HasValue)
            {
                string queryString = context.Request.QueryString.Value ?? string.Empty;
                string qs = queryString.ToLowerInvariant();

                // SQL injection patterns
                bool sqlProbe = qs.Contains("' or ") || qs.Contains("' and ") ||
                                qs.Contains("union select") || qs.Contains("drop table") ||
                                qs.Contains("--") || qs.Contains("/*") ||
                                qs.Contains("xp_") || qs.Contains(";exec") ||
                                qs.Contains("cast(") || qs.Contains("convert(");

                // XSS / injection patterns
                bool xssProbe = qs.Contains("<script") || qs.Contains("javascript:") ||
                                qs.Contains("onerror=") || qs.Contains("onload=") ||
                                qs.Contains("alert(");

                // Path traversal patterns
                bool pathProbe = qs.Contains("../") || qs.Contains("..\\");

                if (sqlProbe || xssProbe || pathProbe)
                {
                    string? userIdStr = context.User.FindFirst(AppConstants.CLAIM_USER_ID)?.Value;
                    if (int.TryParse(userIdStr, out int probeUserId))
                    {
                        ILogger<Program> probeLogger =
                            context.RequestServices.GetRequiredService<ILogger<Program>>();

                        string probeType = sqlProbe ? "SQLi" : (xssProbe ? "XSS" : "PathTraversal");

                        probeLogger.LogWarning(
                            "Input probe detected — UserId:{UserId} Type:{Type} Query:{Query} Path:{Path}",
                            probeUserId, probeType, queryString, context.Request.Path);

                        using IServiceScope scope = context.RequestServices.CreateScope();
                        IAuditLogService auditSvc =
                            scope.ServiceProvider.GetRequiredService<IAuditLogService>();
                        await auditSvc.writeLog(
                            probeUserId,
                            AppConstants.TABLE_USERS,
                            probeUserId,
                            AppConstants.AUDIT_INPUT_PROBE,
                            new { ProbeType = probeType, QueryString = queryString, Path = context.Request.Path.ToString() },
                            context.Connection.RemoteIpAddress?.ToString(),
                            context.Request.Headers["User-Agent"].ToString());
                    }
                }
            }

            await next();
        });

        app.UseHttpsRedirection();
        app.UseStaticFiles();
        app.UseRouting();

        app.UseAuthentication();
        app.UseAuthorization();

        // Routing
        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

        app.Run();
    }
}
