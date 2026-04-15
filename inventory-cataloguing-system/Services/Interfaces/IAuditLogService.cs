/*
* FILE : IAuditLogService.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file defines the IAuditLogService interface, which declares a method for writing audit logs to track user actions on the system.
*/

namespace inventory_cataloguing_system.Services.Interfaces
{
    // 
    // CLASS : IAuditLogService
    // DESCRIPTION : Write-only audit log service interface for tracking user actions on Residences, Rooms, and Items.
    //
    public interface IAuditLogService
    {
        // int userId: the ID of the user performing the action
        // string tableName: the name of the database table affected (e.g. "Residences", "Rooms", "Items")
        // int recordId: the primary key of the affected record (e.g. ResidenceId, RoomId, ItemId)
        // string action: the type of action performed ("CREATE", "UPDATE", "DELETE")
        // object? changeData: for updates, an object containing the changed data; for creates/deletes, this can be null
        // string? ipAddress: optional client IP address for security event tracing
        // string? userAgent: optional User-Agent header, truncated to LEN_USER_AGENT
        Task writeLog(int userId, string tableName, int recordId, string action, object? changeData,
                      string? ipAddress = null, string? userAgent = null);
    }
}
