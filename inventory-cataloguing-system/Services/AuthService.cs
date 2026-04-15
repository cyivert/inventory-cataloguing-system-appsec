/*
* FILE : AuthService.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* The functions in this file are used to handle user authentication, including registration, login with
* account-lockout enforcement, and admin user management operations.
*/

using inventory_cataloguing_system.Constants;
using inventory_cataloguing_system.Database;
using inventory_cataloguing_system.Models;
using inventory_cataloguing_system.Models.ViewModels;
using inventory_cataloguing_system.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace inventory_cataloguing_system.Services
{
    //
    // CLASS : AuthService
    // DESCRIPTION : Implements IAuthService. Handles registration, login (with lockout), and admin user management.
    //
    public class AuthService : IAuthService
    {
        private readonly ApplicationDbContext dbContext;
        private readonly ILogger<AuthService> logger;

        // Pre-computed BCrypt hash used ONLY for constant-time dummy verification when an
        // email is not found. Prevents timing-based email enumeration: without this,
        // unknown-email attempts return in microseconds while valid-email/wrong-password
        // takes ~100 ms (BCrypt work factor). Static so it is computed once per process.
        private static readonly string DUMMY_HASH =
            BCrypt.Net.BCrypt.HashPassword("__dummy__", AppConstants.BCRYPT_WORK_FACTOR);

        //
        // FUNCTION : AuthService()
        // DESCRIPTION : Injects the database context and logger via DI.
        // PARAMETERS :
        //   ApplicationDbContext dbContext - EF Core DB context
        //   ILogger<AuthService> logger    - structured logger
        // RETURNS : n/a
        //
        public AuthService(ApplicationDbContext dbContext, ILogger<AuthService> logger)
        {
            this.dbContext = dbContext;
            this.logger = logger;
            return;
        }

        //
        // FUNCTION : isEmailTaken
        // DESCRIPTION : Checks whether an email address already exists in the database.
        //               Case-insensitive comparison prevents bypassing the check with mixed-case input.
        // PARAMETERS :
        //   string email - email to check
        // RETURNS :
        //   bool - true if already registered, false if available
        //
        public async Task<bool> isEmailTaken(string email)
        {
            bool isTaken = false;

            try
            {
                isTaken = await dbContext.Users.AnyAsync(u => u.Email.ToLower() == email.ToLower());
            }
            catch (Exception ex)
            {
                // Assume taken on error to prevent duplicate accounts from a failed check
                logger.LogError(ex, "Error checking email uniqueness for: {Email}", email);
                isTaken = true;
            }

            return isTaken;
        }

        //
        // FUNCTION : registerUser()
        // DESCRIPTION : Creates a new user account with a BCrypt-hashed password.
        //               New users receive the default ROLE_USER role.
        // PARAMETERS :
        //   RegisterViewModel model - registration details from the form
        // RETURNS :
        //   User? - the newly created user, or null if registration failed
        //
        public async Task<User?> registerUser(RegisterViewModel model)
        {
            User? newUser = null;

            try
            {
                // Hash password — work factor controls computational cost of hashing
                string passwordHash = BCrypt.Net.BCrypt.HashPassword(model.Password, AppConstants.BCRYPT_WORK_FACTOR);

                DateTime nowUtc = DateTime.UtcNow;

                // UserName is derived from the email prefix (everything before @)
                newUser = new User
                {
                    UserName = model.Email.Split('@')[0],
                    Email = model.Email.ToLower().Trim(),
                    PasswordHash = passwordHash,
                    FirstName = model.FirstName.Trim(),
                    LastName = model.LastName.Trim(),
                    Role = AppConstants.ROLE_USER,
                    CreatedAt = nowUtc,
                    UpdatedAt = nowUtc
                };

                await dbContext.Users.AddAsync(newUser);
                await dbContext.SaveChangesAsync();

                logger.LogInformation("New user registered — UserId:{UserId} Email:{Email}",
                    newUser.UserId, newUser.Email);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to register user with email: {Email}", model.Email);
                newUser = null;
            }

            return newUser;
        }

        //
        // FUNCTION : loginUser
        // DESCRIPTION : Verifies credentials and enforces account lockout.
        //               - If the account is currently locked and the lock has not expired: returns LoginResult { IsLockedOut = true }.
        //               - If the lock has expired: auto-unlocks the account before attempting verification.
        //               - On wrong password: increments FailedLoginAttempts; locks the account when MAX_FAILED_LOGIN_ATTEMPTS is reached.
        //               - On success: resets FailedLoginAttempts to 0.
        //               Generic logging avoids exposing whether the email or password was wrong.
        // PARAMETERS :
        //   string email    - provided email
        //   string password - plain-text password to verify against the stored BCrypt hash
        // RETURNS :
        //   LoginResult - carries the authenticated User on success, or lockout details on failure
        //
        public async Task<LoginResult> loginUser(string email, string password)
        {
            LoginResult loginResult = new LoginResult();

            try
            {
                User? foundUser = await dbContext.Users
                    .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower().Trim());

                if (foundUser == null)
                {
                    // Constant-time response: always run BCrypt so response time is
                    // indistinguishable from a valid-email/wrong-password attempt.
                    // Without this, an attacker can enumerate valid emails by timing.
                    BCrypt.Net.BCrypt.Verify(password, DUMMY_HASH);
                    logger.LogWarning("Login attempt for unknown email — email:{Email}", email);
                    return loginResult;
                }

                // ── Lockout check ───────────────────────────────────────────────────
                if (foundUser.IsLocked)
                {
                    if (foundUser.LockoutEnd.HasValue && foundUser.LockoutEnd.Value > DateTime.UtcNow)
                    {
                        // Account still within the lockout window
                        logger.LogWarning(
                            "Login blocked — account locked UserId:{UserId} until:{LockoutEnd}",
                            foundUser.UserId, foundUser.LockoutEnd.Value);

                        loginResult.IsLockedOut = true;
                        loginResult.LockoutEnd = foundUser.LockoutEnd;
                        return loginResult;
                    }

                    // Lockout period has expired — auto-unlock
                    foundUser.IsLocked = false;
                    foundUser.LockoutEnd = null;
                    foundUser.FailedLoginAttempts = 0;
                    foundUser.UpdatedAt = DateTime.UtcNow;
                    await dbContext.SaveChangesAsync();

                    logger.LogInformation("Account auto-unlocked — UserId:{UserId}", foundUser.UserId);
                }

                // ── Password verification ───────────────────────────────────────────
                bool passwordMatches = BCrypt.Net.BCrypt.Verify(password, foundUser.PasswordHash);

                if (passwordMatches)
                {
                    // Success — reset lockout counters
                    foundUser.FailedLoginAttempts = 0;
                    foundUser.UpdatedAt = DateTime.UtcNow;
                    await dbContext.SaveChangesAsync();

                    loginResult.User = foundUser;
                    logger.LogInformation("Successful login — UserId:{UserId}", foundUser.UserId);
                }
                else
                {
                    // Wrong password — increment counter and possibly lock
                    foundUser.FailedLoginAttempts++;
                    foundUser.UpdatedAt = DateTime.UtcNow;

                    if (foundUser.FailedLoginAttempts >= AppConstants.MAX_FAILED_LOGIN_ATTEMPTS)
                    {
                        foundUser.IsLocked = true;
                        foundUser.LockoutEnd = DateTime.UtcNow.AddMinutes(AppConstants.LOCKOUT_DURATION_MINUTES);

                        logger.LogWarning(
                            "Account locked after {Attempts} failed attempts — UserId:{UserId} until:{LockoutEnd}",
                            foundUser.FailedLoginAttempts, foundUser.UserId, foundUser.LockoutEnd.Value);

                        loginResult.IsLockedOut = true;
                        loginResult.LockoutEnd = foundUser.LockoutEnd;
                    }
                    else
                    {
                        logger.LogWarning(
                            "Failed login attempt {Attempts}/{Max} — email:{Email}",
                            foundUser.FailedLoginAttempts, AppConstants.MAX_FAILED_LOGIN_ATTEMPTS, email);
                    }

                    await dbContext.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error during login for email: {Email}", email);
            }

            return loginResult;
        }

        // ── Admin user management ──────────────────────────────────────────────────

        //
        // FUNCTION : getAllUsers
        // DESCRIPTION : Returns all users ordered by creation date descending. Intended for admin views.
        // PARAMETERS : n/a
        // RETURNS : List<User>
        //
        public async Task<List<User>> getAllUsers()
        {
            List<User> users = new List<User>();

            try
            {
                users = await dbContext.Users
                    .OrderByDescending(u => u.CreatedAt)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error fetching all users");
            }

            return users;
        }

        //
        // FUNCTION : getUserById
        // DESCRIPTION : Returns a single user by PK, or null if not found.
        // PARAMETERS :
        //   int userId - the user's primary key
        // RETURNS : User?
        //
        public async Task<User?> getUserById(int userId)
        {
            User? user = null;

            try
            {
                user = await dbContext.Users.FindAsync(userId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error fetching UserId:{UserId}", userId);
            }

            return user;
        }

        //
        // FUNCTION : lockUser
        // DESCRIPTION : Locks the target account for LOCKOUT_DURATION_MINUTES. Used by admin panel.
        // PARAMETERS :
        //   int targetUserId - PK of the user to lock
        // RETURNS :
        //   bool - true on success
        //
        public async Task<bool> lockUser(int targetUserId)
        {
            bool success = false;

            try
            {
                User? user = await dbContext.Users.FindAsync(targetUserId);

                if (user != null)
                {
                    user.IsLocked = true;
                    user.LockoutEnd = DateTime.UtcNow.AddMinutes(AppConstants.LOCKOUT_DURATION_MINUTES);
                    user.UpdatedAt = DateTime.UtcNow;
                    await dbContext.SaveChangesAsync();

                    logger.LogInformation("Admin locked UserId:{UserId}", targetUserId);
                    success = true;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error locking UserId:{UserId}", targetUserId);
            }

            return success;
        }

        //
        // FUNCTION : unlockUser
        // DESCRIPTION : Immediately unlocks the target account and resets the failure counter.
        // PARAMETERS :
        //   int targetUserId - PK of the user to unlock
        // RETURNS :
        //   bool - true on success
        //
        public async Task<bool> unlockUser(int targetUserId)
        {
            bool success = false;

            try
            {
                User? user = await dbContext.Users.FindAsync(targetUserId);

                if (user != null)
                {
                    user.IsLocked = false;
                    user.LockoutEnd = null;
                    user.FailedLoginAttempts = 0;
                    user.UpdatedAt = DateTime.UtcNow;
                    await dbContext.SaveChangesAsync();

                    logger.LogInformation("Admin unlocked UserId:{UserId}", targetUserId);
                    success = true;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error unlocking UserId:{UserId}", targetUserId);
            }

            return success;
        }

        //
        // FUNCTION : updateUserRole
        // DESCRIPTION : Changes a user's role. Only ROLE_USER and ROLE_ADMIN are valid values.
        // PARAMETERS :
        //   int targetUserId - PK of the user to update
        //   string newRole   - the new role string (use AppConstants.ROLE_*)
        // RETURNS :
        //   bool - true on success
        //
        public async Task<bool> updateUserRole(int targetUserId, string newRole)
        {
            bool success = false;

            // Validate role before touching DB
            if (newRole != AppConstants.ROLE_ADMIN && newRole != AppConstants.ROLE_USER)
            {
                logger.LogWarning("Invalid role value attempted: {Role}", newRole);
                return false;
            }

            try
            {
                User? user = await dbContext.Users.FindAsync(targetUserId);

                if (user != null)
                {
                    user.Role = newRole;
                    user.UpdatedAt = DateTime.UtcNow;
                    await dbContext.SaveChangesAsync();

                    logger.LogInformation("Role updated — UserId:{UserId} Role:{Role}", targetUserId, newRole);
                    success = true;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating role for UserId:{UserId}", targetUserId);
            }

            return success;
        }

        //
        // FUNCTION : updateProfilePicture
        // DESCRIPTION : Sets the ProfilePicturePath for the given user. Pass null to clear the picture.
        // PARAMETERS :
        //   int userId    - PK of the user
        //   string? path  - web-relative file path, or null to clear
        // RETURNS :
        //   bool - true on success
        //
        public async Task<bool> updateProfilePicture(int userId, string? path)
        {
            bool success = false;

            try
            {
                User? user = await dbContext.Users.FindAsync(userId);

                if (user != null)
                {
                    user.ProfilePicturePath = path;
                    user.UpdatedAt = DateTime.UtcNow;
                    await dbContext.SaveChangesAsync();

                    logger.LogInformation("Profile picture updated — UserId:{UserId} Path:{Path}", userId, path);
                    success = true;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating profile picture for UserId:{UserId}", userId);
            }

            return success;
        }
    }
}
