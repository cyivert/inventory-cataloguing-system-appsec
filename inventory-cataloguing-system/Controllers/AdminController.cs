/*
* FILE : AdminController.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* Admin panel controller. All actions are restricted to users with the Admin role via
* [Authorize(Roles = "Admin")]. Provides:
*   - Dashboard: system-wide statistics and recent audit events
*   - User management: list all users, lock/unlock accounts, promote/demote roles
*   - Audit log browser: filterable view of all audit events
*
* OWASP coverage:
*   A01 – Broken Access Control: [Authorize(Roles = "Admin")] enforces RBAC on every action
*   A09 – Security Logging & Monitoring: Audit log viewer surfaces all logged events
*/

using inventory_cataloguing_system.Constants;
using inventory_cataloguing_system.Database;
using inventory_cataloguing_system.Models;
using inventory_cataloguing_system.Models.ViewModels;
using inventory_cataloguing_system.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace inventory_cataloguing_system.Controllers
{
    //
    // CLASS : AdminController
    // DESCRIPTION : Restricted to Admin role. Provides system-wide management views.
    //
    [Authorize(Roles = AppConstants.ROLE_ADMIN)]
    public class AdminController : Controller
    {
        private readonly IAuthService authService;
        private readonly IAuditLogService auditLogService;
        private readonly ApplicationDbContext dbContext;
        private readonly ILogger<AdminController> logger;

        //
        // FUNCTION : AdminController()
        // DESCRIPTION : Injects dependencies via DI.
        // PARAMETERS :
        //   IAuthService authService             - user management operations
        //   IAuditLogService auditLogService     - audit log writes for admin actions
        //   ApplicationDbContext dbContext       - direct DB access for aggregate queries
        //   ILogger<AdminController> logger      - structured logger
        // RETURNS : n/a
        //
        public AdminController(IAuthService authService, IAuditLogService auditLogService,
            ApplicationDbContext dbContext, ILogger<AdminController> logger)
        {
            this.authService = authService;
            this.auditLogService = auditLogService;
            this.dbContext = dbContext;
            this.logger = logger;
            return;
        }

        //
        // FUNCTION : getCurrentUserId()
        // DESCRIPTION : Extracts the authenticated admin's UserId from the cookie claims.
        // PARAMETERS : n/a
        // RETURNS : int - UserId, or 0 if claim is missing
        //
        private int getCurrentUserId()
        {
            int userId = 0;
            System.Security.Claims.Claim? claim = User.FindFirst(AppConstants.CLAIM_USER_ID);
            if (claim != null && int.TryParse(claim.Value, out int parsed))
            {
                userId = parsed;
            }
            return userId;
        }

        //
        // FUNCTION : Index()
        // DESCRIPTION : GET — admin dashboard showing system-wide counts and the 20 most recent audit events.
        // PARAMETERS : n/a
        // RETURNS : IActionResult - Dashboard view
        //
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            IActionResult result;

            try
            {
                AdminDashboardViewModel viewModel = new AdminDashboardViewModel
                {
                    TotalUsers = await dbContext.Users.CountAsync(),
                    TotalResidences = await dbContext.Residences.CountAsync(r => !r.IsDeleted),
                    TotalRooms = await dbContext.Rooms.CountAsync(r => !r.IsDeleted),
                    TotalItems = await dbContext.Items.CountAsync(i => !i.IsDeleted),
                    LockedUserCount = await dbContext.Users.CountAsync(u => u.IsLocked),
                    RecentAuditLogs = await dbContext.AuditLogs
                        .Include(a => a.User)
                        .OrderByDescending(a => a.OccurredAt)
                        .Take(20)
                        .ToListAsync()
                };

                result = View(viewModel);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading admin dashboard");
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }

        //
        // FUNCTION : Users()
        // DESCRIPTION : GET — lists all registered users with their role, lock status, and failed-attempt counter.
        // PARAMETERS : n/a
        // RETURNS : IActionResult - User management view
        //
        [HttpGet]
        public async Task<IActionResult> Users()
        {
            IActionResult result;

            try
            {
                List<User> users = await authService.getAllUsers();
                AdminUserListViewModel viewModel = new AdminUserListViewModel { Users = users };
                result = View(viewModel);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading admin user list");
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }

        //
        // FUNCTION : LockUser()
        // DESCRIPTION : POST — locks the target user account for LOCKOUT_DURATION_MINUTES.
        //               Admins cannot lock their own account.
        // PARAMETERS :
        //   int id - UserId of the account to lock
        // RETURNS : IActionResult - redirect to Users list
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LockUser(int id)
        {
            IActionResult result;

            try
            {
                int adminId = getCurrentUserId();

                if (id == adminId)
                {
                    TempData["ErrorMessage"] = "You cannot lock your own account.";
                    result = RedirectToAction("Users");
                    return result;
                }

                bool success = await authService.lockUser(id);

                if (success)
                {
                    // Audit the admin action
                    await auditLogService.writeLog(
                        adminId, AppConstants.TABLE_USERS, id, AppConstants.AUDIT_LOCK,
                        new { LockedByAdmin = adminId },
                        HttpContext.Connection.RemoteIpAddress?.ToString(),
                        Request.Headers.UserAgent.ToString());

                    TempData["SuccessMessage"] = $"User {id} locked.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to lock user.";
                }

                result = RedirectToAction("Users");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error locking UserId:{UserId}", id);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }

        //
        // FUNCTION : UnlockUser()
        // DESCRIPTION : POST — immediately unlocks the target user account and resets the failure counter.
        // PARAMETERS :
        //   int id - UserId of the account to unlock
        // RETURNS : IActionResult - redirect to Users list
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnlockUser(int id)
        {
            IActionResult result;

            try
            {
                int adminId = getCurrentUserId();
                bool success = await authService.unlockUser(id);

                if (success)
                {
                    await auditLogService.writeLog(
                        adminId, AppConstants.TABLE_USERS, id, AppConstants.AUDIT_UNLOCK,
                        new { UnlockedByAdmin = adminId },
                        HttpContext.Connection.RemoteIpAddress?.ToString(),
                        Request.Headers.UserAgent.ToString());

                    TempData["SuccessMessage"] = $"User {id} unlocked.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to unlock user.";
                }

                result = RedirectToAction("Users");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error unlocking UserId:{UserId}", id);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }

        //
        // FUNCTION : SetRole()
        // DESCRIPTION : POST — changes the role of the target user.
        //               Admins cannot demote their own account.
        // PARAMETERS :
        //   int id       - UserId to update
        //   string role  - new role value (ROLE_USER or ROLE_ADMIN)
        // RETURNS : IActionResult - redirect to Users list
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetRole(int id, string role)
        {
            IActionResult result;

            try
            {
                int adminId = getCurrentUserId();

                if (id == adminId && role != AppConstants.ROLE_ADMIN)
                {
                    TempData["ErrorMessage"] = "You cannot remove your own admin role.";
                    result = RedirectToAction("Users");
                    return result;
                }

                bool success = await authService.updateUserRole(id, role);

                if (success)
                {
                    await auditLogService.writeLog(
                        adminId, AppConstants.TABLE_USERS, id, AppConstants.AUDIT_UPDATE,
                        new { NewRole = role, SetByAdmin = adminId },
                        HttpContext.Connection.RemoteIpAddress?.ToString(),
                        Request.Headers.UserAgent.ToString());

                    // ── Privilege escalation audit ──────────────────────────────────
                    // Promoting any account to Admin is a high-risk event — always log
                    // separately with PRIV_ESC action for easy filtering in audit browser.
                    if (role == AppConstants.ROLE_ADMIN)
                    {
                        await auditLogService.writeLog(
                            adminId, AppConstants.TABLE_USERS, id, AppConstants.AUDIT_PRIV_ESC,
                            new { PromotedUserId = id, PromotedToRole = role, ByAdmin = adminId },
                            HttpContext.Connection.RemoteIpAddress?.ToString(),
                            Request.Headers.UserAgent.ToString());
                    }

                    TempData["SuccessMessage"] = $"User {id} role set to {role}.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to update role. Invalid role value.";
                }

                result = RedirectToAction("Users");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error setting role for UserId:{UserId}", id);
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }

        //
        // FUNCTION : AuditLogs()
        // DESCRIPTION : GET — browseable, filterable view of all audit events. Supports filtering by
        //               table name, action type, and user ID. Returns the 200 most recent matching records.
        // PARAMETERS :
        //   string? filterTable  - optional table name filter (e.g. "Items")
        //   string? filterAction - optional action filter (e.g. "DELETE")
        //   int? filterUserId    - optional user ID filter
        // RETURNS : IActionResult - Audit log browser view
        //
        [HttpGet]
        public async Task<IActionResult> AuditLogs(string? filterTable, string? filterAction, int? filterUserId)
        {
            IActionResult result;

            try
            {
                IQueryable<AuditLog> query = dbContext.AuditLogs
                    .Include(a => a.User)
                    .OrderByDescending(a => a.OccurredAt);

                if (!string.IsNullOrWhiteSpace(filterTable))
                {
                    query = query.Where(a => a.TableName == filterTable);
                }

                if (!string.IsNullOrWhiteSpace(filterAction))
                {
                    query = query.Where(a => a.Action == filterAction);
                }

                if (filterUserId.HasValue)
                {
                    query = query.Where(a => a.UserId == filterUserId.Value);
                }

                AdminAuditLogViewModel viewModel = new AdminAuditLogViewModel
                {
                    AuditLogs = await query.Take(200).ToListAsync(),
                    FilterTable = filterTable,
                    FilterAction = filterAction,
                    FilterUserId = filterUserId
                };

                result = View(viewModel);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error loading audit logs");
                result = StatusCode(AppConstants.HTTP_SERVER_ERROR);
            }

            return result;
        }
    }
}
