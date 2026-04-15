/*
* FILE : RoomService.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file implements the RoomService class, which provides functionality to manage rooms within residences in the inventory cataloguing system. 
* The service includes methods to retrieve rooms by residence, get a room by its ID, create new rooms, update existing rooms, and soft-delete rooms. 
* Each method ensures that the user has ownership of the residence associated with the room before allowing any operations, and logs relevant actions 
* and errors for auditing purposes.
*/

using inventory_cataloguing_system.Constants;
using inventory_cataloguing_system.Database;
using inventory_cataloguing_system.Models;
using inventory_cataloguing_system.Models.ViewModels;
using inventory_cataloguing_system.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace inventory_cataloguing_system.Services
{
    public class RoomService : IRoomService
    {
        private readonly ApplicationDbContext dbContext;
        private readonly IAuditLogService auditLogService;
        private readonly ILogger<RoomService> logger;

        // 
        // FUNCTION : RoomService()
        // DESCRIPTION : This constructor initializes the RoomService with the necessary dependencies, including the database context
        //               accessing room data, an audit log service for logging actions related to rooms, and a logger for logging information and errors. 
        // RETURNS : 
        //
        public RoomService(ApplicationDbContext dbContext, IAuditLogService auditLogService, ILogger<RoomService> logger)
        {
            this.dbContext = dbContext;
            this.auditLogService = auditLogService;
            this.logger = logger;
            return;
        }

        // 
        // FUNCTION : getRoomByResidence()
        // DESCRIPTION : This function retrieves all rooms for a given residence, but only if the user owns that residence.
        //               It checks ownership first to prevent unauthorized access to room data. If the user does not own the residence, it logs a warning and returns an empty list.
        //               Any exceptions during the process are caught and logged as errors.
        // PARAMETERS :
        // int residenceId - The ID of the residence for which to fetch rooms.
        // int userId - The ID of the user making the request, used to verify ownership of the residence.
        // RETURNS : 
        // return rooms - A list of Room objects associated with the specified residence, or an empty list if the user does not own the residence or if an error occurs.
        //
        public async Task<List<Room>> getRoomByResidence(int residenceId, int userId)
        {
            List<Room> rooms = new List<Room>();

            try
            {
                // fetch residence to check ownership
                bool ownsResidence = await dbContext.Residences.AnyAsync(r => r.ResidenceId == residenceId && r.UserId == userId && r.IsDeleted == AppConstants.NOT_DELETED);

                // conditionally fetch rooms if user owns the residence
                if (ownsResidence)
                {
                    rooms = await dbContext.Rooms
                        .Where(r => r.ResidenceId == residenceId && r.IsDeleted == AppConstants.NOT_DELETED)                    // filter by residence and exclude deleted rooms
                        .OrderBy(r => r.FloorLevel)                                                                             // sort by floor level first
                        .ThenBy(r => r.RoomName)                                                                                // then sort by room name
                        .ToListAsync();                                                                                         // execute query and get list of rooms
                }
                else
                {
                    logger.LogWarning("Unauthorised rooms fetch — ResidenceId:{ResidenceId} UserId:{UserId}", residenceId, userId);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error fetching rooms for ResidenceId:{ResidenceId} UserId:{UserId}", residenceId, userId);
            }

            return rooms;
        }

        // 
        // FUNCTION : getRoomById
        // DESCRIPTION : This returns non-deleted rooms for a residence after confirming the residence belongs to the userId
        // PARAMETERS :
        // int residenceId - The ID of the residence to which the room belongs, used to verify ownership and filter rooms.
        // int userId - The ID of the user making the request, used to verify ownership of the residence and ensure they have access to the room data.
        // RETURNS : 
        // return room - A Room object that matches the specified roomId and belongs to the residence owned by the user, or null if no such room exists or if an error occurs.
        //
        public async Task<Room?> getRoomById(int roomId, int userId)
        {
            Room? room = null;

            try
            {
                room = await dbContext.Rooms
                    .Include(r => r.Residence)
                    .FirstOrDefaultAsync(r =>
                        r.RoomId == roomId &&
                        r.IsDeleted == AppConstants.NOT_DELETED &&
                        r.Residence!.UserId == userId &&
                        r.Residence.IsDeleted == AppConstants.NOT_DELETED);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Error fetching RoomId:{RoomId} for UserId:{UserId}", roomId, userId);
            }

            return room;
        }

        // 
        // FUNCTION : createRoom()
        // DESCRIPTION : This adds a new room to a residence after confirming the residence belongs to the userId. It also logs the creation in the audit log and handles exceptions by logging errors.
        // PARAMETERS : 
        // RoomFormViewModel model - Validated data from the client containing the details of the room to be created, including the parent residence ID, room name, floor level, and any notes.
        // int userId - The ID of the user making the request, used to verify ownership of the residence and ensure they have permission to create a room within it.
        // RETURNS : 
        // return newRoom - The Room object that was created and saved to the database, including its assigned RoomId, or an exception is thrown if the user does not own the residence or if an error occurs during creation.
        //
        public async Task<Room> createRoom(RoomFormViewModel model, int userId)
        {
            Room newRoom = new Room();

            try
            {
                // confirm the parent residence exists and is owned by this user
                bool ownsResidence = await dbContext.Residences.AnyAsync(r =>
                        r.ResidenceId == model.ResidenceId &&                   // check residence ID matches
                        r.UserId == userId &&                                   // check residence belongs to user
                        r.IsDeleted == AppConstants.NOT_DELETED);               // check residence is not deleted

                // check ownership before creating room to prevent unauthorized access to residence data
                if (ownsResidence)
                {
                    // create new room entity with provided data, trimming whitespace and setting defaults
                    newRoom = new Room
                    {
                        ResidenceId = model.ResidenceId,
                        RoomName = model.RoomName.Trim(),
                        FloorLevel = model.FloorLevel,
                        Notes = model.Notes?.Trim(),
                        IsDeleted = AppConstants.NOT_DELETED,
                        CreatedAt = DateTime.UtcNow
                    };

                    // add new room to database and save changes to generate RoomId
                    await dbContext.Rooms.AddAsync(newRoom);
                    // save changes to persist the new room and generate its RoomId
                    await dbContext.SaveChangesAsync();

                    await auditLogService.writeLog(userId, AppConstants.TABLE_ROOMS, newRoom.RoomId, AppConstants.AUDIT_CREATE, newRoom);

                    logger.LogInformation("Room created — RoomId:{RoomId} ResidenceId:{ResidenceId} UserId:{UserId}", newRoom.RoomId, model.ResidenceId, userId);
                }
                else
                {
                    logger.LogWarning("Unauthorised room create — ResidenceId:{ResidenceId} UserId:{UserId}", model.ResidenceId, userId);
                    throw new UnauthorizedAccessException($"UserId {userId} does not own ResidenceId {model.ResidenceId}");
                }
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating room in ResidenceId:{ResidenceId} for UserId:{UserId}", model.ResidenceId, userId);
                throw;
            }

            return newRoom;
        }


        // 
        // FUNCTION : updateRoom()
        // DESCRIPTION : Updates an existing room after confirming the room belongs to a residence owned by the userId.
        // PARAMETERS :
        // RoomFormViewModel model - Validated data from the client containing the updated details of the room, including the room ID, parent residence ID, room name, floor level, and any notes.
        // int userId - The ID of the user making the request, used to verify ownership of the residence and ensure they have permission to update the room within it.
        // RETURNS : 
        // return success - A boolean value indicating whether the update was successful (true) or if the room was not found, not owned by the user, or if an error occurred (false).
        //
        public async Task<bool> updateRoom(RoomFormViewModel model, int userId)
        {
            bool success = false;

            try
            {
                // fetch existing room and include residence to check ownership and ensure the room belongs to a residence owned by the user
                Room? existing = await dbContext.Rooms.Include(r => r.Residence).FirstOrDefaultAsync(r =>
                        r.RoomId == model.RoomId &&
                        r.IsDeleted == AppConstants.NOT_DELETED &&
                        r.Residence!.UserId == userId &&
                        r.Residence.IsDeleted == AppConstants.NOT_DELETED);

                // check if the room exists and belongs to a residence owned by the user before updating to prevent unauthorized access to residence data
                if (existing != null)
                {
                    Room snapshot = new Room
                    {
                        RoomId = existing.RoomId,
                        RoomName = existing.RoomName,
                        FloorLevel = existing.FloorLevel,
                        Notes = existing.Notes
                    };

                    // update room properties with new values from the model, trimming whitespace and setting updated timestamp
                    existing.RoomName = model.RoomName.Trim();
                    existing.FloorLevel = model.FloorLevel;
                    existing.Notes = model.Notes?.Trim();
                    existing.UpdatedAt = DateTime.UtcNow;

                    // save changes to persist the updated room data
                    await dbContext.SaveChangesAsync();

                    // log the update action in the audit log with a snapshot of the room's state before the update
                    await auditLogService.writeLog(userId, AppConstants.TABLE_ROOMS, existing.RoomId, AppConstants.AUDIT_UPDATE, snapshot);

                    logger.LogInformation("Room updated — RoomId:{RoomId} UserId:{UserId}", existing.RoomId, userId);

                    success = true;
                }
                else
                {
                    logger.LogWarning("Update failed — RoomId:{RoomId} not found or not owned by UserId:{UserId}", model.RoomId, userId);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating RoomId:{RoomId} for UserId:{UserId}", model.RoomId, userId);
            }

            return success;
        }

        // 
        // FUNCTION : softDeleteRoom()
        // DESCRIPTION : Deletes a room by setting its IsDeleted flag to true, but only if the room belongs to a residence owned by the userId.
        // PARAMETERS :
        // int roomId - The ID of the room to be soft-deleted, used to identify the specific room record in the database.
        // int userId - The ID of the user making the request, used to verify ownership of the residence to which the room belongs and ensure they have permission to delete it.
        // RETURNS : 
        // return success - A boolean value indicating whether the soft-delete was successful (true) or if the room was not found, not owned by the user, or if an error occurred (false).
        //
        public async Task<bool> softDeleteRoom(int roomId, int userId)
        {
            bool success = false;

            try
            {
                // check if the room exists and belongs to a residence owned by the user before soft-deleting to prevent unauthorized access to residence data
                Room? room = await dbContext.Rooms.Include(r => r.Items).Include(r => r.Residence).FirstOrDefaultAsync(r =>
                        r.RoomId == roomId &&
                        r.IsDeleted == AppConstants.NOT_DELETED &&
                        r.Residence!.UserId == userId &&
                        r.Residence.IsDeleted == AppConstants.NOT_DELETED);

                // if the room exists and belongs to a residence owned by the user, perform a soft-delete by setting IsDeleted to true and updating the UpdatedAt timestamp
                if (room != null)
                {
                    DateTime deletedAt = DateTime.UtcNow;

                    // also soft-delete all items in the room to maintain data integrity and prevent orphaned records
                    foreach (Item item in room.Items)
                    {
                        item.IsDeleted = AppConstants.SOFT_DELETED;
                        item.UpdatedAt = deletedAt;
                    }

                    // soft-delete the room itself
                    room.IsDeleted = AppConstants.SOFT_DELETED;
                    room.UpdatedAt = deletedAt;

                    // save changes to persist the soft-deletion of the room and its items
                    await dbContext.SaveChangesAsync();

                    // log the delete action in the audit log with details of the room that was deleted
                    await auditLogService.writeLog(userId, AppConstants.TABLE_ROOMS, roomId, AppConstants.AUDIT_DELETE, new { roomId, deletedAt });

                    logger.LogInformation("Room soft-deleted — RoomId:{RoomId} UserId:{UserId}", roomId, userId);

                    success = true;
                }
                else
                {
                    logger.LogWarning("Soft-delete failed — RoomId:{RoomId} not found or not owned by UserId:{UserId}", roomId, userId);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex,"Error soft-deleting RoomId:{RoomId} for UserId:{UserId}", roomId, userId);
            }

            return success;
        }
    }
}
