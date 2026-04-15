/*
* FILE : ResidenceService.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file implements the ResidenceService class, which provides functionality for managing residences in the inventory cataloguing system. 
* The service includes methods for retrieving residences by user, getting residence details and summaries, creating new residences, updating existing residences, 
* and performing soft deletes. It interacts with the database context to manage residence records and uses an audit log service to track changes made to residences for accountability and auditing purposes.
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
    // CLASS : ResidenceService
    // DESCRIPTION : Implements IResidenceService, providing business logic for all residence operations including
    //               retrieving, creating, updating, and soft-deleting residences with audit logging.
    //
    public class ResidenceService : IResidenceService
    {
        private readonly ApplicationDbContext dbContext;
        private readonly IAuditLogService auditLogService;
        private readonly ILogger<ResidenceService> logger;

        //
        // FUNCTION : ResidenceService()
        // DESCRIPTION : This constructor initializes the ResidenceService with the necessary dependencies, including the database context for managing residence records,
        //               an audit log service for tracking changes to residences, and a logger for logging information and errors related to residence operations.
        // PARAMETERS :
        // ApplicationDbContext dbContext - the database context used for querying and managing residence records in the database.
        // IAuditLogService auditLogService - the service used for writing audit logs to track user actions on residences, such as creation, updates, and deletions.
        // ILogger<ResidenceService> logger - the logger used for logging information about residence operations, such as successful creations and updates, as well as any errors that occur during these processes.
        // RETURNS : n/a
        //
        public ResidenceService(ApplicationDbContext dbContext, IAuditLogService auditLogService, ILogger<ResidenceService> logger)
        {
            this.dbContext = dbContext;
            this.auditLogService = auditLogService;
            this.logger = logger;
            return;
        }

        //
        // FUNCTION : getResidenceByUser()
        // DESCRIPTION : This function retrieves all residences associated with a specific user, ordered by city name. It filters out any residences that have been marked as deleted.
        // PARAMETERS :
        // int userId - The unique identifier of the user whose residences are to be retrieved.
        // RETURNS :
        // return residences - A list of Residence objects that belong to the specified user and are not marked as deleted, ordered by city name.
        //                     If an error occurs during the database query, an empty list is returned and the error is logged.
        //
        public async Task<List<Residence>> getResidenceByUser(int userId)
        {
            // initialize an empty list to hold the residences
            List<Residence> residences = new List<Residence>();

            try
            {
                // fetch residences for the user, excluding deleted ones, and order by city
                residences = await dbContext.Residences.Where(r => r.UserId == userId && r.IsDeleted == AppConstants.NOT_DELETED).OrderBy(r => r.City).ToListAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error fetching residences for UserId:{UserId}", userId);
            }

            return residences;
        }


        //
        // FUNCTION : getResidenceSummaries()
        // DESCRIPTION : This function retrieves a summary for every active residence owned by the specified user in a single database round-trip.
        //               For each residence it calculates the room count, total non-deleted item count, and total estimated value of those items.
        //               Residences are ordered by city then address.
        // PARAMETERS :
        // int userId - The unique identifier of the user whose residence summaries are to be retrieved.
        // RETURNS :
        // return summaries - A list of ResidenceSummaryViewModel objects, one per active residence.
        //                    Returns an empty list if the user has no residences or an error occurs.
        //
        public async Task<List<ResidenceSummaryViewModel>> getResidenceSummaries(int userId)
        {
            List<ResidenceSummaryViewModel> summaries = new List<ResidenceSummaryViewModel>();

            try
            {
                // Load all non-deleted residences with their non-deleted rooms and items in one query
                List<Residence> residences = await dbContext.Residences
                    .Include(r => r.Rooms.Where(room => room.IsDeleted == AppConstants.NOT_DELETED))            // only include non-deleted rooms
                    .ThenInclude(room => room.Items.Where(i => i.IsDeleted == AppConstants.NOT_DELETED))        // only include non-deleted items for those rooms
                    .Where(r => r.UserId == userId && r.IsDeleted == AppConstants.NOT_DELETED)                  // only include non-deleted residences for the user
                    .OrderBy(r => r.City)                                                                       // order residences by city first
                    .ThenBy(r => r.AddressLine1)                                                                // then order by address line 1
                    .ToListAsync();                                                                             // execute the query and get the list of residences with their rooms and items

                // Build a summary view model for each residence
                foreach (Residence residence in residences)
                {
                    int roomCount = residence.Rooms.Count;
                    int totalItems = residence.Rooms.Sum(r => r.Items.Count);
                    decimal totalValue = residence.Rooms.SelectMany(r => r.Items).Sum(i => i.EstimatedValue ?? 0m);

                    summaries.Add(new ResidenceSummaryViewModel
                    {
                        Residence = residence,
                        RoomCount = roomCount,
                        TotalItemCount = totalItems,
                        TotalEstimatedValue = totalValue,
                        Rooms = new List<Room>()     // not needed for the index listing
                    });
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error fetching residence summaries for UserId:{UserId}", userId);
            }

            return summaries;
        }

        //
        // FUNCTION : getResidenceById()
        // DESCRIPTION : This function retrieves a specific residence by its unique identifier (residenceId) and the associated user identifier (userId). It ensures that the residence belongs to the
        //               specified user and has not been marked as deleted. If the residence is found, it is returned; otherwise, null is returned. Any exceptions encountered during the
        //               database query are logged for debugging purposes.
        // PARAMETERS :
        // int residenceId - The unique identifier of the residence to be retrieved.
        // int userId - The unique identifier of the user to whom the residence belongs.
        // RETURNS :
        // return residence - A Residence object that matches the specified residenceId and userId, and is not marked as deleted. If no such residence is found, null is returned.
        //             If an error occurs during the database query, null is returned and the error is logged.
        //
        public async Task<Residence?> getResidenceById(int residenceId, int userId)
        {
            Residence? residence = null;

            try
            {
                residence = await dbContext.Residences.FirstOrDefaultAsync(r => r.ResidenceId == residenceId && r.UserId == userId && r.IsDeleted == AppConstants.NOT_DELETED);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Error fetching ResidenceId:{ResidenceId} for UserId:{UserId}",
                    residenceId, userId);
            }

            return residence;
        }

        //
        // FUNCTION : getResidenceSummary()
        // DESCRIPTION : This function generates a summary of a residence, including the residence details, the count of rooms, the total count of items across all rooms, and the total
        //               estimated value of those items. It first retrieves the residence to ensure it belongs to the specified user and is not marked as deleted.
        //               Then, it loads the associated rooms and their items, filtering out any that are marked as deleted. The function calculates the total number of items and their estimated
        //               value, and constructs a ResidenceSummaryViewModel to encapsulate all this information. If any exceptions occur during this process, they are logged for debugging purposes.
        // PARAMETERS :
        // int residenceId - The unique identifier of the residence for which the summary is to be generated.
        // int userId - The unique identifier of the user to whom the residence belongs, used to ensure that the residence is not accessed by unauthorized users.
        // RETURNS :
        // return summary - A ResidenceSummaryViewModel object that contains the residence details, the count of rooms, the total count of items, and the total estimated value of those items.
        //                  If the residence is not found or an error occurs, null is returned and the error is logged.
        //
        public async Task<ResidenceSummaryViewModel?> getResidenceSummary(int residenceId, int userId)
        {
            ResidenceSummaryViewModel? summary = null;

            try
            {
                // fetch the residence to ensure it belongs to the user and is not deleted
                Residence? residence = await dbContext.Residences.FirstOrDefaultAsync(r => r.ResidenceId == residenceId && r.UserId == userId && r.IsDeleted == AppConstants.NOT_DELETED);

                if (residence != null)
                {
                    // load rooms with their items and categories, filtering out deleted rooms and items
                    List<Room> rooms = await dbContext.Rooms
                        .Include(r => r.Items.Where(i => i.IsDeleted == AppConstants.NOT_DELETED))                          // only include non-deleted items
                        .ThenInclude(i => i.Category)                                                                       // include category for each item
                        .Where(r => r.ResidenceId == residenceId && r.IsDeleted == AppConstants.NOT_DELETED)                // only include non-deleted rooms for the residence
                        .OrderBy(r => r.FloorLevel)                                                                         // order rooms by floor level first
                        .ThenBy(r => r.RoomName)                                                                            // then order by room name
                        .ToListAsync();                                                                                     // execute the query and get the list of rooms

                    // calculate total items and total estimated value across all rooms
                    int totalItems = rooms.Sum(r => r.Items.Count);

                    decimal totalValue = rooms.SelectMany(r => r.Items).Sum(i => i.EstimatedValue ?? 0m); // sum the estimated value of all items, treating null as 0
                    
                    // build the summary view model with the residence, room count, total item count, total estimated value, and the list of rooms
                    summary = new ResidenceSummaryViewModel
                    {
                        Residence = residence,
                        RoomCount = rooms.Count,
                        TotalItemCount = totalItems,
                        TotalEstimatedValue = totalValue,
                        Rooms = rooms
                    };
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error building summary for ResidenceId:{ResidenceId} UserId:{UserId}", residenceId, userId);
            }

            return summary;
        }

        //
        // FUNCTION : createResidence()
        // DESCRIPTION : - This function creates a new residence record in the database based on the provided ResidenceFormViewModel and the userId of the owner.
        //               It constructs a Residence object from the form data, ensuring that all string fields are trimmed and formatted appropriately (e.g., postal code is converted to uppercase).
        //               The new residence is then added to the database context and saved. After successfully saving the residence, an audit log entry is created to record the creation action.
        //               - If any exceptions occur during this process, they are logged for debugging purposes, and the exception is re-thrown to be handled by the calling controller.
        // PARAMETERS :
        // ResidenceFormViewModel model - The view model containing the data for the new residence, typically populated from a form submission.
        // int userId - The unique identifier of the user who owns the residence, used to associate the residence with the correct user and for audit logging.
        // RETURNS :
        // return newResidence - The Residence object that was created and saved to the database. If an error occurs, the exception is re-thrown and should be handled by the controller.
        public async Task<Residence> createResidence(ResidenceFormViewModel model, int userId)
        {
            // initialize a new Residence object to hold the data for the new residence
            Residence newResidence = new Residence();

            try
            {
                // construct the Residence object from the form data, ensuring that string fields are trimmed and formatted appropriately
                newResidence = new Residence
                {
                    UserId = userId,
                    AddressLine1 = model.AddressLine1.Trim(),
                    AddressLine2 = model.AddressLine2?.Trim(),
                    City = model.City.Trim(),
                    Province = model.Province.Trim(),
                    PostalCode = model.PostalCode.Trim().ToUpper(),
                    Country = model.Country.Trim(),
                    ResidenceType = model.ResidenceType?.Trim(),
                    YearBuilt = model.YearBuilt,
                    SquareFootage = model.SquareFootage,
                    IsDeleted = AppConstants.NOT_DELETED,
                    CreatedAt = DateTime.UtcNow
                };

                // add the new residence to the database context and save changes
                await dbContext.Residences.AddAsync(newResidence);

                // save the new residence to the database to generate the ResidenceId, which is needed for the audit log
                await dbContext.SaveChangesAsync();

                // write audit log after successful save
                await auditLogService.writeLog(
                    userId,
                    AppConstants.TABLE_RESIDENCES,
                    newResidence.ResidenceId,
                    AppConstants.AUDIT_CREATE,
                    newResidence);

                logger.LogInformation("Residence created — ResidenceId:{ResidenceId} UserId:{UserId}", newResidence.ResidenceId, userId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating residence for UserId:{UserId}", userId);
                throw;
            }

            return newResidence;
        }

        //
        // FUNCTION : updateResidence()
        // DESCRIPTION : This function updates an existing residence after verifying ownership. Returns false if the residence is not found or does not belong to the user.
        // PARAMETERS :
        // ResidenceFormViewModel model - The view model containing the updated data for the residence, typically populated from a form submission.
        // int userId - The unique identifier of the user who owns the residence, used to ensure that the residence is not accessed by unauthorized users and for audit logging.
        // RETURNS :
        // return success - A boolean value indicating whether the update operation was successful. It returns true if the residence was found and updated successfully; otherwise, it returns false.
        //
        public async Task<bool> updateResidence(ResidenceFormViewModel model, int userId)
        {
            bool success = false;

            try
            {
                // fetch the existing residence to ensure it belongs to the user and is not deleted
                Residence? existing = await dbContext.Residences.FirstOrDefaultAsync(r => r.ResidenceId == model.ResidenceId && r.UserId == userId && r.IsDeleted == AppConstants.NOT_DELETED);

                if (existing != null)
                {
                    // create a snapshot of the existing residence for audit logging before applying updates
                    Residence snapshot = new Residence
                    {
                        ResidenceId = existing.ResidenceId,
                        AddressLine1 = existing.AddressLine1,
                        AddressLine2 = existing.AddressLine2,
                        City = existing.City,
                        Province = existing.Province,
                        PostalCode = existing.PostalCode,
                        Country = existing.Country,
                        ResidenceType = existing.ResidenceType,
                        YearBuilt = existing.YearBuilt,
                        SquareFootage = existing.SquareFootage
                    };

                    // apply updates from the form model to the existing residence, ensuring that string fields are trimmed and formatted appropriately
                    existing.AddressLine1 = model.AddressLine1.Trim();
                    existing.AddressLine2 = model.AddressLine2?.Trim();
                    existing.City = model.City.Trim();
                    existing.Province = model.Province.Trim();
                    existing.PostalCode = model.PostalCode.Trim().ToUpper();
                    existing.Country = model.Country.Trim();
                    existing.ResidenceType = model.ResidenceType?.Trim();
                    existing.YearBuilt = model.YearBuilt;
                    existing.SquareFootage = model.SquareFootage;
                    existing.UpdatedAt = DateTime.UtcNow;

                    // save the updated residence to the database
                    await dbContext.SaveChangesAsync();

                    // write audit log after successful update, including the snapshot of the residence before changes
                    await auditLogService.writeLog(userId, AppConstants.TABLE_RESIDENCES, existing.ResidenceId, AppConstants.AUDIT_UPDATE, snapshot);

                    logger.LogInformation("Residence updated — ResidenceId:{ResidenceId} UserId:{UserId}", existing.ResidenceId, userId);

                    success = true;
                }
                else
                {
                    logger.LogWarning("Update failed — ResidenceId:{ResidenceId} not found or not owned by UserId:{UserId}", model.ResidenceId, userId);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating ResidenceId:{ResidenceId} for UserId:{UserId}", model.ResidenceId, userId);
            }

            return success;
        }

        //
        // FUNCTION : softDeleteResidence()
        // DESCRIPTION : This function performs a soft delete of a residence by marking it and all its associated rooms and items as deleted in the database.
        //               It first retrieves the residence to ensure it belongs to the specified user and is not already marked as deleted.
        // PARAMETERS :
        // int residenceId - The unique identifier of the residence to be soft-deleted.
        // int userId - The unique identifier of the user to whom the residence belongs, used to ensure that the residence is not accessed by unauthorized users and for audit logging.
        // RETURNS :
        // return success - A boolean value indicating whether the soft delete operation was successful.
        //
        public async Task<bool> softDeleteResidence(int residenceId, int userId)
        {
            bool success = false;

            try
            {
                // fetch the residence along with its rooms and items to ensure it belongs to the user and is not deleted
                Residence? residence = await dbContext.Residences.Include(r => r.Rooms).ThenInclude(room => room.Items).FirstOrDefaultAsync(r =>
                        r.ResidenceId == residenceId &&
                        r.UserId == userId &&
                        r.IsDeleted == AppConstants.NOT_DELETED);

                if (residence != null)
                {
                    DateTime deletedAt = DateTime.UtcNow;

                    // mark all items in all rooms as deleted
                    foreach (Room room in residence.Rooms)
                    {
                        foreach (Item item in room.Items)
                        {
                            // mark the item as deleted and set the updated timestamp
                            item.IsDeleted = AppConstants.SOFT_DELETED;
                            item.UpdatedAt = deletedAt;
                        }
                        // mark the room as deleted and set the updated timestamp
                        room.IsDeleted = AppConstants.SOFT_DELETED;
                        room.UpdatedAt = deletedAt;
                    }

                    // mark the residence as deleted
                    residence.IsDeleted = AppConstants.SOFT_DELETED;
                    residence.UpdatedAt = deletedAt;

                    // save all changes to the database, which will update the residence, its rooms, and their items in a single transaction
                    await dbContext.SaveChangesAsync();

                    // write audit log after successful soft-delete, including the residenceId and timestamp of deletion
                    await auditLogService.writeLog(userId, AppConstants.TABLE_RESIDENCES, residenceId, AppConstants.AUDIT_DELETE, new { residenceId, deletedAt });

                    logger.LogInformation("Residence soft-deleted — ResidenceId:{ResidenceId} UserId:{UserId}", residenceId, userId);

                    success = true;
                }
                else
                {
                    logger.LogWarning("Soft-delete failed — ResidenceId:{ResidenceId} not found or not owned by UserId:{UserId}", residenceId, userId);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error soft-deleting ResidenceId:{ResidenceId} for UserId:{UserId}", residenceId, userId);
            }

            return success;
        }
    }
}
