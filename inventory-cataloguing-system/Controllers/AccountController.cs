/*
* FILE : AccountController.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file implements the AccountController class, which handles user account-related actions such as registration, login, and logout. 
* The controller interacts with the IAuthService to perform authentication operations and uses ASP.NET Core's cookie authentication to manage user sessions securely.
* It also includes structured logging to track important events and errors during authentication processes.
*/

using System.Security.Claims;
using System.Text.Json;
using inventory_cataloguing_system.Constants;
using inventory_cataloguing_system.Models;
using inventory_cataloguing_system.Models.ViewModels;
using inventory_cataloguing_system.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace inventory_cataloguing_system.Controllers
{

    //
    // CLASS : AccountController
    // DESCRIPTION : This controller handles user account-related actions, including registration, login, logout, and profile management.
    public class AccountController : Controller
    {
        private readonly IAuthService authService;
        private readonly IFileUploadService fileUploadService;
        private readonly IAuditLogService auditLogService;
        private readonly IWebHostEnvironment environment;
        private readonly IMemoryCache cache;
        private readonly ILogger<AccountController> logger;

        //
        // FUNCTION : AccountController()
        // DESCRIPTION : Injects auth service, file upload service, audit log service, memory cache, environment, and logger via DI.
        // PARAMETERS :
        //   IAuthService authService                   - handles register/login business logic
        //   IFileUploadService fileUploadService       - handles profile picture upload
        //   IAuditLogService auditLogService           - writes audit events for profile access and changes
        //   IMemoryCache cache                         - singleton cache for credential stuffing window tracking
        //   IWebHostEnvironment environment            - provides wwwroot path
        //   ILogger<AccountController> logger          - structured logger
        // RETURNS : n/a
        //
        public AccountController(
            IAuthService authService,
            IFileUploadService fileUploadService,
            IAuditLogService auditLogService,
            IMemoryCache cache,
            IWebHostEnvironment environment,
            ILogger<AccountController> logger)
        {
            this.authService = authService;
            this.fileUploadService = fileUploadService;
            this.auditLogService = auditLogService;
            this.cache = cache;
            this.environment = environment;
            this.logger = logger;
            return;
        }

        //
        // FUNCTION : Register()
        // DESCRIPTION : GET — displays the registration form.
        // PARAMETERS : n/a
        // RETURNS :
        // return result - an IActionResult that renders the registration view, allowing users to input their details to create a new account.
        //
        [HttpGet]
        public IActionResult Register()
        {
            IActionResult result = View();
            return result;
        }


        //
        // FUNCTION : Register()
        // DESCRIPTION : POST — validates form data, checks email uniqueness,
        //               creates the account, and redirects to login on success.
        // PARAMETERS :
        // RegisterViewModel model - Bound registration details from the form submission, including first name, last name, email, password, and confirm password.
        // RETURNS :
        // return result - an IActionResult that either redirects to the login page on successful registration or re-renders the registration view with error messages if validation fails or if the email is already taken.
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            IActionResult result;

            try
            {
                if (!ModelState.IsValid)
                {
                    result = View(model);
                }
                else
                {
                    // Check for duplicate email before attempting to save
                    bool emailTaken = await authService.isEmailTaken(model.Email);

                    if (emailTaken)
                    {
                        ModelState.AddModelError("Email", "An account with this email already exists.");
                        result = View(model);
                    }
                    else
                    {
                        User? newUser = await authService.registerUser(model);

                        if (newUser != null)
                        {
                            logger.LogInformation("Registration successful — UserId:{UserId}", newUser.UserId);
                            TempData["SuccessMessage"] = "Account created. Please log in.";
                            result = RedirectToAction("Login");
                        }
                        else
                        {
                            ModelState.AddModelError(string.Empty, "Registration failed. Please try again.");
                            result = View(model);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error during registration");
                ModelState.AddModelError(string.Empty, "An unexpected error occurred. Please try again.");
                result = View(model);
            }

            return result;
        }

        //
        // FUNCTION :  Login()
        // DESCRIPTION : GET — displays the login form, allowing users to enter their email and password to access their account. This action simply returns the login view without any additional processing.
        // PARAMETERS : n/a
        // RETURNS :
        // return result - an IActionResult that renders the login view, providing users with the interface to input their credentials for authentication.
        //
        [HttpGet]
        public IActionResult Login()
        {
            IActionResult result = View();
            return result;
        }

        //
        // FUNCTION : Login()
        // DESCRIPTION : POST — verifies credentials and issues an HttpOnly cookie containing the UserId, email, and full name as claims.
        // PARAMETERS : 
        // LoginViewModel model - Bound login credentials from the form submission, including email and password.
        // RETURNS :
        // return result - an IActionResult that redirects to the Residence index page on successful login or re-renders the login view with an error message if authentication fails.
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            IActionResult result;

            try
            {
                if (!ModelState.IsValid)
                {
                    result = View(model);
                }
                else
                {
                    Models.LoginResult loginResult = await authService.loginUser(model.Email, model.Password);

                    if (loginResult.IsLockedOut)
                    {
                        // Inform the user about the lockout without disclosing internal details
                        string lockMsg = loginResult.LockoutEnd.HasValue
                            ? $"Account temporarily locked. Try again after {loginResult.LockoutEnd.Value.ToLocalTime():HH:mm}."
                            : "Account temporarily locked. Please try again later.";

                        ModelState.AddModelError(string.Empty, lockMsg);
                        result = View(model);
                    }
                    else if (loginResult.User != null)
                    {
                        Models.User user = loginResult.User;

                        // Build claims for the auth cookie — include Role for RBAC
                        List<Claim> claims = new List<Claim>
                        {
                            new Claim(AppConstants.CLAIM_USER_ID, user.UserId.ToString()),
                            new Claim(AppConstants.CLAIM_EMAIL, user.Email),
                            new Claim(AppConstants.CLAIM_FULL_NAME, $"{user.FirstName} {user.LastName}"),
                            new Claim(ClaimTypes.Name, user.Email),
                            new Claim(ClaimTypes.Role, user.Role)   // enables [Authorize(Roles = "Admin")]
                        };

                        ClaimsIdentity claimsIdentity = new ClaimsIdentity(
                            claims,
                            CookieAuthenticationDefaults.AuthenticationScheme);

                        AuthenticationProperties authProperties = new AuthenticationProperties
                        {
                            // Cookie does not persist after browser is closed — no "remember me" for security
                            IsPersistent = false
                        };

                        await HttpContext.SignInAsync(
                            CookieAuthenticationDefaults.AuthenticationScheme,
                            new ClaimsPrincipal(claimsIdentity),
                            authProperties);

                        logger.LogInformation("Login successful — UserId:{UserId} Role:{Role}",
                            user.UserId, user.Role);

                        // ── Admin login audit (break-glass equivalent) ──────────────────
                        // Any Admin sign-in is a high-privilege event and always audited
                        if (user.Role == AppConstants.ROLE_ADMIN)
                        {
                            await auditLogService.writeLog(
                                user.UserId,
                                AppConstants.TABLE_USERS,
                                user.UserId,
                                AppConstants.AUDIT_ADMIN_LOGIN,
                                new { Email = user.Email },
                                HttpContext.Connection.RemoteIpAddress?.ToString(),
                                Request.Headers["User-Agent"].ToString());
                        }

                        result = RedirectToAction("Index", "Residence");
                    }
                    else
                    {
                        // Generic message — avoids leaking whether email or password was wrong
                        ModelState.AddModelError(string.Empty, "Invalid email or password.");

                        // ── Credential stuffing detection ──────────────────────────────
                        // Track per-IP failed login counts in a sliding window.
                        // Multiple fails from one IP across different accounts = stuffing pattern.
                        string clientIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                        string stuffKey = $"cred_stuff:{clientIp}";

                        // List<T> is a ref type — GetOrCreate stores a shared pointer.
                        // Mutate in-place under lock: no cache.Set needed (which would reset TTL),
                        // and lock prevents concurrent threads corrupting the list.
                        List<DateTime> failTimestamps = cache.GetOrCreate(stuffKey, entry =>
                        {
                            entry.AbsoluteExpirationRelativeToNow =
                                TimeSpan.FromMinutes(AppConstants.CRED_STUFF_WINDOW_MINUTES);
                            return new List<DateTime>();
                        })!;

                        int stuffCount;
                        lock (failTimestamps)
                        {
                            failTimestamps.Add(DateTime.UtcNow);
                            stuffCount = failTimestamps.Count;
                        }

                        if (stuffCount >= AppConstants.CRED_STUFF_THRESHOLD)
                        {
                            logger.LogWarning(
                                "Credential stuffing pattern detected — IP:{Ip} Attempts:{Count} in {Window}min",
                                clientIp, stuffCount, AppConstants.CRED_STUFF_WINDOW_MINUTES);

                            // Structured log (no DB audit — no authenticated userId to attach)
                            // Ops team picks this up from log aggregator (OWASP A09)
                        }

                        result = View(model);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error during login");
                ModelState.AddModelError(string.Empty, "An unexpected error occurred. Please try again.");
                result = View(model);
            }

            return result;
        }

        //
        // FUNCTION : Logout()
        // DESCRIPTION : POST — invalidates the auth cookie immediately and redirects to the login page. POST-only to prevent CSRF logout attacks.
        // PARAMETERS : n/a
        // RETURNS :
        // return result - an IActionResult that redirects the user to the login page after successfully logging out by invalidating the authentication cookie.
        //
        //
        // FUNCTION : AccessDenied()
        // DESCRIPTION : GET — shown when an authenticated user tries to access a resource
        //               they are not authorised for (e.g. a regular user accessing an admin page).
        // PARAMETERS : n/a
        // RETURNS : IActionResult - Access Denied view
        //
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        //
        // FUNCTION : Profile()
        // DESCRIPTION : GET — displays the authenticated user's profile page, including current profile picture.
        // PARAMETERS : n/a
        // RETURNS : IActionResult - Profile view with the User entity in ViewBag
        //
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            IActionResult result;

            try
            {
                string? userIdStr = User.FindFirstValue(AppConstants.CLAIM_USER_ID);

                if (!int.TryParse(userIdStr, out int userId))
                {
                    result = RedirectToAction("Login");
                }
                else
                {
                    User? user = await authService.getUserById(userId);

                    if (user == null)
                    {
                        result = RedirectToAction("Login");
                    }
                    else
                    {
                        // Audit the profile page access — supports OWASP A09 monitoring
                        await auditLogService.writeLog(
                            userId,
                            AppConstants.TABLE_USERS,
                            userId,
                            AppConstants.AUDIT_VIEW,
                            new { Action = "ProfilePageAccessed" },
                            HttpContext.Connection.RemoteIpAddress?.ToString(),
                            Request.Headers["User-Agent"].ToString());

                        ViewBag.CurrentPicture = user.ProfilePicturePath;
                        ViewBag.AllowedExtensions = string.Join(", ", AppConstants.ALLOWED_IMAGE_EXTENSIONS);
                        ViewBag.MaxUploadMb = AppConstants.MAX_UPLOAD_SIZE_MB;
                        result = View();
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading profile page");
                result = RedirectToAction("Login");
            }

            return result;
        }

        //
        // FUNCTION : UploadProfilePicture()
        // DESCRIPTION : POST — validates and saves a new profile picture, then re-issues the auth cookie
        //               so the ProfilePicture claim reflects the new path immediately (no re-login needed).
        // PARAMETERS :
        //   IFormFile file - the uploaded image file from the multipart form
        // RETURNS : IActionResult - redirects to Profile on success, or re-shows with error on failure
        //
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> UploadProfilePicture(IFormFile file)
        {
            IActionResult result;

            try
            {
                string? userIdStr = User.FindFirstValue(AppConstants.CLAIM_USER_ID);

                if (!int.TryParse(userIdStr, out int userId))
                {
                    result = RedirectToAction("Login");
                    return result;
                }

                if (file == null || file.Length == 0)
                {
                    TempData["ErrorMessage"] = "No file selected.";
                    result = RedirectToAction("Profile");
                    return result;
                }

                if (!fileUploadService.isValidFileType(file))
                {
                    TempData["ErrorMessage"] = "Invalid file type. Allowed: .jpg, .jpeg, .png, .gif, .webp";
                    result = RedirectToAction("Profile");
                    return result;
                }

                if (file.Length > AppConstants.MAX_UPLOAD_SIZE_BYTES)
                {
                    TempData["ErrorMessage"] = $"File too large. Maximum size is {AppConstants.MAX_UPLOAD_SIZE_MB} MB.";
                    result = RedirectToAction("Profile");
                    return result;
                }

                // Upload file — returns web-relative path or null on failure
                string? newPath = await fileUploadService.uploadProfilePicture(file, environment);

                if (newPath == null)
                {
                    TempData["ErrorMessage"] = "Upload failed. Please try again.";
                    result = RedirectToAction("Profile");
                    return result;
                }

                // Fetch user now — needed for old-path cleanup and cookie refresh.
                // Single DB hit serves both purposes (avoids redundant round-trip in refreshAuthCookie).
                User? user = await authService.getUserById(userId);
                string? oldPath = user?.ProfilePicturePath;

                // ── Persist to DB FIRST ─────────────────────────────────────────────
                // Delete old file only after DB confirms success.
                // Reverse order would lose the old avatar permanently if SaveChanges fails.
                bool saved = await authService.updateProfilePicture(userId, newPath);

                if (!saved)
                {
                    // DB failed — clean up the just-uploaded file so disk doesn't accumulate orphans
                    fileUploadService.deleteFile(newPath, environment);
                    TempData["ErrorMessage"] = "Failed to save profile picture. Please try again.";
                    result = RedirectToAction("Profile");
                    return result;
                }

                // DB confirmed — safe to remove old file now
                if (!string.IsNullOrWhiteSpace(oldPath))
                {
                    fileUploadService.deleteFile(oldPath, environment);
                }

                // Audit the profile picture change (UPDATE on Users table)
                await auditLogService.writeLog(
                    userId,
                    AppConstants.TABLE_USERS,
                    userId,
                    AppConstants.AUDIT_UPDATE,
                    new { Field = "ProfilePicturePath", NewPath = newPath },
                    HttpContext.Connection.RemoteIpAddress?.ToString(),
                    Request.Headers["User-Agent"].ToString());

                // Re-issue auth cookie — pass the already-fetched user to avoid a second DB hit
                if (user != null)
                {
                    await refreshAuthCookie(user, newPath);
                }

                logger.LogInformation("Profile picture updated — UserId:{UserId}", userId);
                TempData["SuccessMessage"] = "Profile picture updated.";
                result = RedirectToAction("Profile");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error uploading profile picture");
                TempData["ErrorMessage"] = "An unexpected error occurred. Please try again.";
                result = RedirectToAction("Profile");
            }

            return result;
        }

        //
        // FUNCTION : refreshAuthCookie()
        // DESCRIPTION : Re-issues the authentication cookie with all existing claims plus an updated
        //               ProfilePicture claim. Preserves Role, FullName, Email, and UserId claims.
        //               Accepts a pre-fetched User to avoid an extra DB round-trip.
        // PARAMETERS :
        //   User   user        - already-fetched user entity (avoids duplicate DB call)
        //   string? picturePath - the new profile picture path (null clears the claim)
        // RETURNS : Task
        //
        private async Task refreshAuthCookie(User user, string? picturePath)
        {
            List<Claim> claims = new List<Claim>
            {
                new Claim(AppConstants.CLAIM_USER_ID, user.UserId.ToString()),
                new Claim(AppConstants.CLAIM_EMAIL, user.Email),
                new Claim(AppConstants.CLAIM_FULL_NAME, $"{user.FirstName} {user.LastName}"),
                new Claim(ClaimTypes.Name, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            if (!string.IsNullOrWhiteSpace(picturePath))
            {
                claims.Add(new Claim(AppConstants.CLAIM_PROFILE_PIC, picturePath));
            }

            ClaimsIdentity claimsIdentity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            AuthenticationProperties authProperties = new AuthenticationProperties
            {
                IsPersistent = false
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);
        }

        //
        // FUNCTION : KeepAlive()
        // DESCRIPTION : GET — lightweight ping endpoint called by the client-side session timeout
        //               script when the user clicks "Stay signed in". Any authenticated request
        //               automatically refreshes the sliding auth cookie; no explicit action needed.
        // PARAMETERS : n/a
        // RETURNS : IActionResult - 200 OK (JSON)
        //
        [HttpGet]
        [Authorize]
        public IActionResult KeepAlive()
        {
            return Ok(new { alive = true });
        }

        //
        // FUNCTION : Logout()
        // DESCRIPTION : POST — logs the user out by invalidating the authentication cookie and redirects to the login page.
        // PARAMETERS : n/a
        // RETURNS :
        // result - an IActionResult that redirects the user to the login page after successfully logging out by invalidating the authentication cookie.
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            // SignOutAsync removes the cookie from the browser
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            logger.LogInformation("User logged out");
            IActionResult result = RedirectToAction("Login");
            return result;
        }
    }
}
