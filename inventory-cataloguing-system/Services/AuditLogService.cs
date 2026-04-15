/*
* FILE : AuditLogService.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file implements the AuditLogService class, which provides functionality to write audit logs to the database. The service captures details about user actions, including 
* the affected table and record, the type of action performed, and any relevant change data. This allows for tracking and auditing of changes made to Residences, Rooms, and
* Items in the inventory cataloguing system.
*/

/*
 * REFERENCE:
 * Microsoft. (2023). System.Text.Json namespace. Microsoft Learn. https://learn.microsoft.com/en-us/dotnet/api/system.text.json
 */

using System.Text.Json;
using inventory_cataloguing_system.Database;
using inventory_cataloguing_system.Models;
using inventory_cataloguing_system.Services.Interfaces;

namespace inventory_cataloguing_system.Services
{
    // 
    // CLASS : AuditLogService
    // DESCRIPTION : This class implements the IAuditLogService interface, providing functionality to write audit logs to the database.
    //
    public class AuditLogService : IAuditLogService
    {
        private readonly ApplicationDbContext dbContext;
        private readonly ILogger<AuditLogService> logger;


        //
        // FUNCTION : AuditLogService()
        // DESCRIPTION : This constructor initializes the AuditLogService with the necessary dependencies, including the database context for storing audit logs
        //               and a logger for logging information and errors related to audit logging.
        // PARAMETERS : 
        // AuditLogService(ApplicationDbContext dbContext, ILogger<AuditLogService> logger) - the constructor takes an ApplicationDbContext for database operations and an ILogger for logging.
        //                                                                                    The dbContext is used to add new audit log entries to the database, while the logger is used to log
        //                                                                                    successful writes and any errors that occur during the logging process.
        // RETURNS : n/a
        //
        public AuditLogService(ApplicationDbContext dbContext, ILogger<AuditLogService> logger)
        {
            this.dbContext = dbContext;
            this.logger = logger;
            return;
        }

        //
        // FUNCTION : writeLog()
        // DESCRIPTION : This function writes an audit log entry to the database, capturing details about the user action, the affected table and record, and any changes made.
        // PARAMETERS : 
        // int userId - the ID of the user performing the action, used to track who made the change.
        // string tableName - the name of the database table affected by the action (e.g. "Residences", "Rooms", "Items"), used to identify where the change occurred.
        // int recordId - the primary key of the affected record (e.g. ResidenceId, RoomId, ItemId), used to identify which specific record was changed.
        // string action - a description of the action performed (e.g. "CREATE", "UPDATE", "DELETE"), used to specify what type of change was made.
        // object? changeData - an optional parameter that can contain any relevant data about the change (e.g. the new values for an update, or the deleted record's data),
        //                      which will be serialized to JSON and stored in the audit log for reference.
        // RETURNS : n/a
        //
        public async Task writeLog(int userId, string tableName, int recordId, string action, object? changeData,
                                   string? ipAddress = null, string? userAgent = null)
        {
            try
            {
                // Serialize changeData to JSON for storage in the database; if changeData is null, store null
                string? jsonSnapshot = changeData != null ? JsonSerializer.Serialize(changeData) : null;

                // Truncate user agent to the column limit if needed
                string? truncatedAgent = userAgent != null && userAgent.Length > inventory_cataloguing_system.Constants.AppConstants.LEN_USER_AGENT
                    ? userAgent.Substring(0, inventory_cataloguing_system.Constants.AppConstants.LEN_USER_AGENT)
                    : userAgent;

                // Create a new AuditLog entry
                AuditLog auditEntry = new AuditLog
                {
                    UserId = userId,
                    TableName = tableName,
                    RecordId = recordId,
                    Action = action,
                    ChangedData = jsonSnapshot,
                    IpAddress = ipAddress,
                    UserAgent = truncatedAgent,
                    OccurredAt = DateTime.UtcNow
                };

                await dbContext.AuditLogs.AddAsync(auditEntry);         // Add the new audit log entry to the database context
                await dbContext.SaveChangesAsync();                     // Save changes to the database

                logger.LogInformation("Audit log written: UserId={UserId}, TableName={TableName}, RecordId={RecordId}, Action={Action}", userId, tableName, recordId, action);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to write audit log: UserId={UserId}, TableName={TableName}, RecordId={RecordId}, Action={Action}", userId, tableName, recordId, action);
                throw;
            }

            return;
        }
    }
}
