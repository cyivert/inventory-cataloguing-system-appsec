/*
* FILE : AdminViewModels.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* View models for admin panel views: dashboard summary, user management list, and audit log browser.
*/

using inventory_cataloguing_system.Models;

namespace inventory_cataloguing_system.Models.ViewModels
{
    /*
     * CLASS : AdminDashboardViewModel
     * DESCRIPTION : Data displayed on the admin dashboard (counts + recent audit activity).
     */
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalResidences { get; set; }
        public int TotalRooms { get; set; }
        public int TotalItems { get; set; }
        public int LockedUserCount { get; set; }
        public List<AuditLog> RecentAuditLogs { get; set; } = new List<AuditLog>();
    }

    /*
     * CLASS : AdminUserListViewModel
     * DESCRIPTION : Data displayed on the user management page.
     */
    public class AdminUserListViewModel
    {
        public List<User> Users { get; set; } = new List<User>();
    }

    /*
     * CLASS : AdminAuditLogViewModel
     * DESCRIPTION : Data displayed on the audit log browser page.
     *               Supports optional filtering by table name, action type, and user ID.
     */
    public class AdminAuditLogViewModel
    {
        public List<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

        // Optional filters
        public string? FilterTable { get; set; }
        public string? FilterAction { get; set; }
        public int? FilterUserId { get; set; }

        // Available filter options for dropdowns
        public List<string> AvailableTables { get; set; } = new List<string>
        {
            "Residences", "Rooms", "Items", "Users"
        };

        public List<string> AvailableActions { get; set; } = new List<string>
        {
            "CREATE", "UPDATE", "DELETE", "LOCK", "UNLOCK"
        };
    }
}
