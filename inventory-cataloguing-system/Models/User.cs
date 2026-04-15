/*
* FILE : User.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This class defines the User model, which represents a registered application user. 
* Each user has a unique ID, username, email, password hash, first and last name, phone number, and timestamps for when the account was created and last updated. 
* The User model also has a one-to-many relationship with the Residence model, meaning that one user can have many residences, but each residence can only belong to one user. 
* Additionally, the User model has a one-to-many relationship with the AuditLog model, allowing us to track all actions performed by each user for auditing purposes.
*/

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using inventory_cataloguing_system.Constants;

namespace inventory_cataloguing_system.Models
{
    /*
     * CLASS : User
     * DESCRIPTION : Represents a registered application user.
     *               PasswordHash stores only the BCrypt hash – never plain text.
     *               UpdatedAt is !NULL (set to CreatedAt on insert, updated on change).
     */

    public class User
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int UserId { get; set; }

        [Required]
        [MaxLength(AppConstants.LEN_USERNAME)]
        public string UserName { get; set; } = string.Empty;

        [Required]
        [MaxLength(AppConstants.LEN_EMAIL)]
        public string Email { get; set; } = string.Empty;

        // bCrypt hashhing
        [Required]
        [MaxLength(AppConstants.LEN_PASSWORD_HASH)] // 60 chars for bCrypt hash
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [MaxLength(AppConstants.LEN_NAME)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [MaxLength(AppConstants.LEN_NAME)]
        public string LastName { get; set; } = string.Empty;

        [MaxLength(AppConstants.LEN_PHONE)]
        public string? PhoneNumber { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; }

        // !NULL per schema — initialised to CreatedAt on insert
        [Required]
        public DateTime UpdatedAt { get; set; }

        // Role: "User" (default) or "Admin"
        [Required]
        [MaxLength(AppConstants.LEN_ROLE)]
        public string Role { get; set; } = AppConstants.ROLE_USER;

        // ── Account lockout fields ─────────────────────────────────────────────
        // Set to true after MAX_FAILED_LOGIN_ATTEMPTS consecutive failures
        [Required]
        public bool IsLocked { get; set; } = false;

        // When the lock expires — null means not locked
        public DateTime? LockoutEnd { get; set; }

        // Counter reset to 0 on successful login
        [Required]
        public int FailedLoginAttempts { get; set; } = 0;

        // ── Profile picture ────────────────────────────────────────────────────
        // Web-relative path to the user's avatar, e.g. "/uploads/avatars/guid.jpg"
        // Null = no picture set (UI shows default placeholder)
        [MaxLength(AppConstants.LEN_FILE_PATH)]
        public string? ProfilePicturePath { get; set; }

        // Making sure that one user can have many residences, but each residence can only belong to one user (one-to-many relationship)
        public ICollection<Residence> Residences { get; set; } = new List<Residence>();
        public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
    }
}
