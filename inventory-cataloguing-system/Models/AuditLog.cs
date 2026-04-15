/*
* FILE : AuditLog.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This class defines the AuditLog model, which is used to log all create, update, and delete actions performed on 
* Residences, Rooms, and Items. Each log entry records the user who performed the action, the table affected, the 
* primary key of the affected record, the type of action (CREATE/UPDATE/DELETE), any changed data (for updates), 
* and a timestamp of when the action occurred.
*/


using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using inventory_cataloguing_system.Constants;

namespace inventory_cataloguing_system.Models
{
    /*
     * CLASS : AuditLog
     * DESCRIPTION : This class logs all create/update/delete actions performed on Residences, Rooms, and Items.
     *               The logs are stored in the database and can be used for auditing and debugging purposes.
     */
    public class AuditLog
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int AuditId { get; set; }

        // The user who performed the action
        [Required]
        public int UserId { get; set; }

        // Which table was modified (e.g. "Residences", "Rooms", "Items")
        [Required]
        [MaxLength(AppConstants.LEN_AUDIT_TABLE_NAME)]
        public string TableName { get; set; } = string.Empty;

        // The primary key of the affected row
        [Required]
        public int RecordId { get; set; }

        // Action performed: CREATE / UPDATE / DELETE
        [Required]
        [MaxLength(AppConstants.LEN_AUDIT_ACTION)]
        public string Action { get; set; } = string.Empty;

        public string? ChangedData { get; set; }

        // IP address of the client that triggered this action (IPv4 or IPv6)
        [MaxLength(AppConstants.LEN_IP_ADDRESS)]
        public string? IpAddress { get; set; }

        // Truncated User-Agent header for browser/client identification
        [MaxLength(AppConstants.LEN_USER_AGENT)]
        public string? UserAgent { get; set; }

        [Required]
        public DateTime OccurredAt { get; set; }

        // ── Navigation property ────────────────────────────────────────────────
        public User? User { get; set; }
    }
}
