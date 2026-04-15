/*
* FILE : LoginResult.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* Data transfer object returned by AuthService.loginUser(). Carries both the authenticated
* user (on success) and lockout state (on failure), letting the controller show accurate
* feedback without making a second database round-trip.
*/

namespace inventory_cataloguing_system.Models
{
    /*
     * CLASS : LoginResult
     * DESCRIPTION : Encapsulates the outcome of a login attempt.
     *               User != null means authentication succeeded.
     *               IsLockedOut == true means the account is currently locked.
     */
    public class LoginResult
    {
        // Non-null when credentials were valid and account is not locked.
        public User? User { get; set; }

        // True when the account has been locked due to too many failed attempts.
        public bool IsLockedOut { get; set; } = false;

        // When the lock expires (UTC). Only meaningful when IsLockedOut == true.
        public DateTime? LockoutEnd { get; set; }
    }
}
