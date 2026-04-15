/*
* FILE : IAuthService
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file defines the IAuthService interface, which outlines the contract for an authentication service in the inventory cataloguing system.
*/

using inventory_cataloguing_system.Models;
using inventory_cataloguing_system.Models.ViewModels;

namespace inventory_cataloguing_system.Services.Interfaces
{
    //
    // CLASS : IAuthService
    // DESCRIPTION : Interface for authentication service, defining methods for user registration, login, and admin user management.
    //
    public interface IAuthService
    {
        // METHOD : registerUser
        // DESCRIPTION : Registers a new user based on the provided registration details.
        Task<User?> registerUser(RegisterViewModel model);

        // METHOD : loginUser
        // DESCRIPTION : Authenticates a user based on the provided email and password.
        //               Returns a LoginResult that carries both the user (on success) and lockout state (on failure).
        Task<LoginResult> loginUser(string email, string password);

        // METHOD : isEmailTaken
        // DESCRIPTION : Checks whether the email address is already registered.
        Task<bool> isEmailTaken(string email);

        // ── Admin user management ──────────────────────────────────────────────

        // METHOD : getAllUsers
        // DESCRIPTION : Returns all registered users ordered by creation date descending. Admin-only.
        Task<List<User>> getAllUsers();

        // METHOD : getUserById
        // DESCRIPTION : Returns a single user by PK, or null if not found.
        Task<User?> getUserById(int userId);

        // METHOD : lockUser
        // DESCRIPTION : Locks the specified account for LOCKOUT_DURATION_MINUTES. Admin-only.
        Task<bool> lockUser(int targetUserId);

        // METHOD : unlockUser
        // DESCRIPTION : Immediately unlocks the specified account and resets the failed-attempt counter. Admin-only.
        Task<bool> unlockUser(int targetUserId);

        // METHOD : updateUserRole
        // DESCRIPTION : Changes the role of the target user (ROLE_USER / ROLE_ADMIN). Admin-only.
        Task<bool> updateUserRole(int targetUserId, string newRole);

        // METHOD : updateProfilePicture
        // DESCRIPTION : Updates the ProfilePicturePath for the given user. Pass null to clear.
        Task<bool> updateProfilePicture(int userId, string? path);
    }
}
