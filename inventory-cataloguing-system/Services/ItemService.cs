/*
* FILE : ItemService.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This function implements the ItemService class, which provides functionality for managing items in the inventory cataloguing system. It interacts with the database 
* to perform CRUD operations on items, and may also include business logic related to item management, such as validation, estimation of item value, and handling of item-related data for display in the UI.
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
    // CLASS : ItemService
    // DESCRIPTION : This class provides functionality for managing items in the inventory cataloguing system. It interacts with the database to perform CRUD operations on items, and may also include business logic related to item management, such as validation, estimation of item value, and handling of item-related data for display in the UI.
    public class ItemService : IItemService
    {
        private readonly ApplicationDbContext dbContext;
        private readonly IAuditLogService auditLogService;
        private readonly ILogger<ItemService> logger;

        //
        // FUNCTION : ItemService()
        // DESCRIPTION : This constructor initializes the ItemService with the necessary dependencies, including the database context for item management,
        //               an audit log service for tracking changes to items, and a logger for logging information and errors related to item operations.
        // PARAMETERS : 
        // ApplicationDbContext dbContext - the database context used for querying and managing item records in the database, allowing the service to perform CRUD operations on items.
        // IAuditLogService auditLogService - the audit log service used to write audit logs whenever items are created, updated, or deleted, enabling tracking of user actions on items for auditing purposes.
        // ILogger<ItemService> logger - the logger used for logging information about item operations, such as successful creations, updates, deletions, and any errors that occur during these processes.
        // RETURNS : n/a
        //
        public ItemService(ApplicationDbContext dbContext, IAuditLogService auditLogService, ILogger<ItemService> logger)
        {
            this.dbContext = dbContext;
            this.auditLogService = auditLogService;
            this.logger = logger;
            return;
        }

        //
        // FUNCTION :getItemByRoom()
        // DESCRIPTION : This function retrieves a list of items that belong to a specific room.
        //               It first checks if the user has ownership of the room by verifying that the room's parent residence is owned by the user.
        //               If the user is authorized, it fetches the items from the database, including their associated categories, and returns them in an ordered list.
        //               If the user is not authorized or if an error occurs during the database operation, it logs the appropriate warnings or errors.
        // PARAMETERS : 
        // int roomId - The ID of the room for which to fetch items.
        // int userId - The ID of the user making the request, used for authorization checks.
        // RETURNS :
        // return items - A list of items that belong to the specified room, or an empty list if the user is not authorized or if an error occurs. Each item includes its associated category information.
        //
        public async Task<List<Item>> getItemsByRoom(int roomId, int userId)
        {
            List<Item> items = new List<Item>();

            try
            {
                // Verify the room's parent residence is owned by this user
                bool ownsRoom = await dbContext.Rooms.AnyAsync(r => r.RoomId == roomId && r.IsDeleted == AppConstants.NOT_DELETED && r.Residence!.UserId == userId && r.Residence.IsDeleted == AppConstants.NOT_DELETED);

                // check if user is authorized to access this room's items
                if (ownsRoom)
                {
                    // Fetch items for the room, including category information, and order by item name
                    items = await dbContext.Items.Include(i => i.Category).Where(i => i.RoomId == roomId && i.IsDeleted == AppConstants.NOT_DELETED).OrderBy(i => i.ItemName).ToListAsync();
                }
                else
                {
                    logger.LogWarning(
                        "Unauthorised items fetch — RoomId:{RoomId} UserId:{UserId}", roomId, userId);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Error fetching items for RoomId:{RoomId} UserId:{UserId}", roomId, userId);
            }

            return items;
        }

        //
        // FUNCTION : getItemById()
        // DESCRIPTION : This function retrieves a specific item by its ID, ensuring that the item belongs to a room that is part of a residence owned by the specified user.
        //               It performs a database query that includes related category and room information, and checks for soft deletion flags to ensure only active records are returned.
        //               If the item is found and the user is authorized, it returns the item; otherwise, it logs appropriate warnings or errors.
        // PARAMETERS : 
        // int itemId - The ID of the item to retrieve.
        // int userId - The ID of the user making the request, used for authorization checks to ensure the item belongs to a residence owned by the user.
        // RETURNS :
        // return item - The item that matches the specified ID and belongs to a residence owned by the user, or null if the item is not found or if the user is not authorized to access it.
        //               The returned item includes its associated category and room information.
        //
        public async Task<Item?> getItemById(int itemId, int userId)
        {
            Item? item = null;

            try
            {
                // fetch the item by ID, including category and room information, and ensure it belongs to a residence owned by the user
                item = await dbContext.Items.Include(i => i.Category).Include(i => i.Room).ThenInclude(r => r!.Residence).FirstOrDefaultAsync(i =>
                        i.ItemId == itemId &&                                       // match item ID
                        i.IsDeleted == AppConstants.NOT_DELETED &&                  // ensure item is not soft-deleted
                        i.Room!.IsDeleted == AppConstants.NOT_DELETED &&            // ensure associated room is not soft-deleted
                        i.Room.Residence!.UserId == userId &&                       // ensure the room's parent residence is owned by the user
                        i.Room.Residence.IsDeleted == AppConstants.NOT_DELETED);    // ensure the residence is not soft-deleted
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Error fetching ItemId:{ItemId} for UserId:{UserId}", itemId, userId);
            }

            return item;
        }

        //
        // FUNCTION : createItem()
        // DESCRIPTION : This function creates a new item in the database based on the provided ItemFormViewModel and the user ID of the creator. It first checks if the user has
        //               ownership of the room specified in the model, ensuring that they are authorized to add an item to that room. If the user is authorized, it creates a new Item
        //               entity, populates its properties from the view model, and saves it to the database. After successfully creating the item, it writes an audit log entry to track
        //               the creation action and logs an informational message. If the user is not authorized or if any errors occur during the process, it logs appropriate warnings or errors and throws exceptions as needed.
        // PARAMETERS : 
        // ItemFormViewModel model - The view model containing the data for the new item to be created, including properties such as:
        //                           RoomId, CategoryId, ItemName, Condition, Brand, ModelNumber, SerialNumber, PurchaseDate, PurchasePrice, EstimatedValue, and Description.
        // RETURNS :
        // return newItem - The newly created item entity that was saved to the database, including its generated ItemId and other properties.
        // If the creation fails due to authorization issues or errors, an exception is thrown instead.
        //
        public async Task<Item> createItem(ItemFormViewModel model, int userId)
        {
            Item newItem = new Item();

            try
            {
                bool ownsRoom = await dbContext.Rooms.AnyAsync(r =>
                        r.RoomId == model.RoomId &&                                     // ensure the room ID matches
                        r.IsDeleted == AppConstants.NOT_DELETED &&                      // ensure the room is not soft-deleted
                        r.Residence!.UserId == userId &&                                // ensure the room's parent residence is owned by the user
                        r.Residence.IsDeleted == AppConstants.NOT_DELETED);             // ensure the residence is not soft-deleted

                if (ownsRoom)
                {
                    newItem = new Item
                    {
                        RoomId = model.RoomId,
                        CategoryId = model.CategoryId,
                        ItemName = model.ItemName.Trim(),
                        Condition = model.Condition,
                        Brand = model.Brand?.Trim(),
                        ModelNumber = model.ModelNumber?.Trim(),
                        SerialNumber = model.SerialNumber?.Trim(),
                        PurchaseDate = model.PurchaseDate,
                        PurchasePrice = model.PurchasePrice,
                        EstimatedValue = model.EstimatedValue,
                        Description = model.Description?.Trim(),
                        IsDeleted = AppConstants.NOT_DELETED,
                        CreatedAt = DateTime.UtcNow
                    };

                    await dbContext.Items.AddAsync(newItem);    // add the new item to the database context
                    await dbContext.SaveChangesAsync();         // save changes to the database, which will generate the ItemId for the new item

                    // write an audit log entry for the item creation
                    await auditLogService.writeLog(userId, AppConstants.TABLE_ITEMS, newItem.ItemId, AppConstants.AUDIT_CREATE, newItem);

                    logger.LogInformation("Item created — ItemId:{ItemId} RoomId:{RoomId} UserId:{UserId}", newItem.ItemId, model.RoomId, userId);
                }
                else
                {
                    logger.LogWarning("Unauthorised item create — RoomId:{RoomId} UserId:{UserId}", model.RoomId, userId);
                    throw new UnauthorizedAccessException($"UserId {userId} does not own RoomId {model.RoomId}");
                }
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creating item in RoomId:{RoomId} for UserId:{UserId}", model.RoomId, userId);
                throw;
            }

            return newItem;
        }

        //
        // FUNCTION : updateItem()
        // DESCRIPTION : - This function updates an existing item in the database based on the provided ItemFormViewModel and the user ID of the person making the update.
        //               It first retrieves the existing item from the database, including its associated room and residence information, to verify that the item belongs to a
        //               residence owned by the user and that it is not soft-deleted.
        //               - If the item exists and the user is authorized to update it, the function applies the changes from the view model to the existing item entity, updates
        //               its UpdatedAt timestamp, and saves the changes to the database.
        //               - After successfully updating the item, it writes an audit log entry to track the update action and logs an informational message.
        //               - If the item does not exist, if the user is not authorized, or if any errors occur during the process, it logs appropriate warnings or errors and returns
        //               false to indicate that the update was unsuccessful.
        // PARAMETERS : 
        // ItemFormViewModel model - The view model containing the updated data for the item, including properties such as:
        // int userId - The ID of the user making the update request, used for authorization checks to ensure the item belongs to a residence owned by the user.
        // RETURNS :
        // return success - A boolean value indicating whether the item was successfully updated (true) or if the update failed due to authorization issues, item not found, or errors (false).
        //
        public async Task<bool> updateItem(ItemFormViewModel model, int userId)
        {
            bool success = false;

            try
            {
                // fetch the existing item, including its room and residence information, to verify ownership and ensure it is not soft-deleted
                Item? existing = await dbContext.Items.Include(i => i.Room).ThenInclude(r => r!.Residence).FirstOrDefaultAsync(i =>
                        i.ItemId == model.ItemId &&
                        i.IsDeleted == AppConstants.NOT_DELETED &&
                        i.Room!.IsDeleted == AppConstants.NOT_DELETED &&
                        i.Room.Residence!.UserId == userId &&
                        i.Room.Residence.IsDeleted == AppConstants.NOT_DELETED);

                // check if the item exists and the user is authorized to update it
                if (existing != null)
                {
                    // snapshot for audit log before applying changes
                    Item snapshot = new Item
                    {
                        ItemId = existing.ItemId,
                        ItemName = existing.ItemName,
                        Condition = existing.Condition,
                        Brand = existing.Brand,
                        ModelNumber = existing.ModelNumber,
                        SerialNumber = existing.SerialNumber,
                        PurchaseDate = existing.PurchaseDate,
                        PurchasePrice = existing.PurchasePrice,
                        EstimatedValue = existing.EstimatedValue,
                        CategoryId = existing.CategoryId,
                        Description = existing.Description
                    };

                    // apply updates from the model to the existing item
                    existing.CategoryId = model.CategoryId;
                    existing.ItemName = model.ItemName.Trim();
                    existing.Condition = model.Condition;
                    existing.Brand = model.Brand?.Trim();
                    existing.ModelNumber = model.ModelNumber?.Trim();
                    existing.SerialNumber = model.SerialNumber?.Trim();
                    existing.PurchaseDate = model.PurchaseDate;
                    existing.PurchasePrice = model.PurchasePrice;
                    existing.EstimatedValue = model.EstimatedValue;
                    existing.Description = model.Description?.Trim();
                    existing.UpdatedAt = DateTime.UtcNow;  // reset on every save

                    await dbContext.SaveChangesAsync();

                    await auditLogService.writeLog(userId, AppConstants.TABLE_ITEMS, existing.ItemId, AppConstants.AUDIT_UPDATE, snapshot);

                    logger.LogInformation("Item updated — ItemId:{ItemId} UserId:{UserId}", existing.ItemId, userId);

                    success = true;
                }
                else
                {
                    logger.LogWarning("Update failed — ItemId:{ItemId} not found or not owned by UserId:{UserId}", model.ItemId, userId);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating ItemId:{ItemId} for UserId:{UserId}", model.ItemId, userId);
            }

            return success;
        }

        //
        // FUNCTION : softDeleteItem()
        // DESCRIPTION : - This function performs a soft delete of an item by setting its IsDeleted flag to true.
        //               It first retrieves the item from the database, including its associated room and residence information, to verify that the item belongs to a residence
        //               owned by the user and that it is not already soft-deleted.
        //               - If the item exists and the user is authorized to delete it, the function updates the IsDeleted flag, sets the UpdatedAt timestamp, and saves the changes
        //               to the database. After successfully soft-deleting the item, it writes an audit log entry to track the deletion action and logs an informational message.
        //               - If the item does not exist, if the user is not authorized, or if any errors occur during the process, it logs appropriate warnings or errors and returns
        //               false to indicate that the deletion was unsuccessful.
        // PARAMETERS : 
        // int itemId - The ID of the item to be soft-deleted.
        // int userId - The ID of the user making the delete request, used for authorization checks to ensure the item belongs to a residence owned by the user.
        // RETURNS :
        // return success - A boolean value indicating whether the item was successfully soft-deleted (true) or if the deletion failed due to authorization issues, item not found, or errors (false).
        //
        public async Task<bool> softDeleteItem(int itemId, int userId)
        {
            bool success = false;

            try
            {
                Item? item = await dbContext.Items.Include(i => i.Room).ThenInclude(r => r!.Residence).FirstOrDefaultAsync(i =>
                        i.ItemId == itemId &&                                               // ensure the item ID matches
                        i.IsDeleted == AppConstants.NOT_DELETED &&                          // ensure the item is not already soft-deleted
                        i.Room!.IsDeleted == AppConstants.NOT_DELETED &&                    // ensure the associated room is not soft-deleted
                        i.Room.Residence!.UserId == userId &&                               // ensure the room's parent residence is owned by the user
                        i.Room.Residence.IsDeleted == AppConstants.NOT_DELETED);            // ensure the residence is not soft-deleted

                // check if the item exists and the user is authorized to delete it
                if (item != null)
                {
                    item.IsDeleted = AppConstants.SOFT_DELETED;
                    item.UpdatedAt = DateTime.UtcNow;

                    // save changes to the database, which will mark the item as soft-deleted
                    await dbContext.SaveChangesAsync();

                    // write an audit log entry for the item deletion
                    await auditLogService.writeLog(userId, AppConstants.TABLE_ITEMS, itemId, AppConstants.AUDIT_DELETE, new { itemId });

                    logger.LogInformation("Item soft-deleted — ItemId:{ItemId} UserId:{UserId}", itemId, userId);

                    success = true;
                }
                else
                {
                    logger.LogWarning("Soft-delete failed — ItemId:{ItemId} not found or not owned by UserId:{UserId}", itemId, userId);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error soft-deleting ItemId:{ItemId} for UserId:{UserId}", itemId, userId);
            }

            return success;
        }


        //
        // FUNCTION : searchItems
        // DESCRIPTION : This function performs a search for items based on the provided search criteria, which may include a text query, category ID, and condition.
        //               It ensures that the search is scoped to items that belong to residences owned by the specified user and that are not soft-deleted.
        // PARAMETERS : 
        // int userId - The ID of the user making the search request, used to scope the search to items that belong to residences owned by the user.
        // string? query - An optional text query to search for in item names and brands. The search is case-insensitive and matches partial strings.
        // int? categoryId - An optional category ID to filter the search results by a specific category.
        // string? condition - An optional condition string to filter the search results by item condition (e.g., "new", "good", "fair", "poor").
        // RETURNS :
        // return results - A list of items that match the search criteria and belong to residences owned by the user. Each item includes its associated category information.
        //                  If no items match the criteria, an empty list is returned.
        //
        public async Task<List<Item>> searchItems(int userId, string? query, int? categoryId, string? condition)
        {
            List<Item> results = new List<Item>();

            try
            {
                // start with a base query that includes necessary joins and filters to ensure we only search within items that belong to residences owned by the user and are not soft-deleted
                IQueryable<Item> baseQuery = dbContext.Items.Include(i => i.Category).Include(i => i.Room).ThenInclude(r => r!.Residence).Where(i =>
                        i.IsDeleted == AppConstants.NOT_DELETED &&                                      // ensure the item is not soft-deleted
                        i.Room!.IsDeleted == AppConstants.NOT_DELETED &&                                // ensure the associated room is not soft-deleted
                        i.Room.Residence!.UserId == userId &&                                           // ensure the room's parent residence is owned by the user
                        i.Room.Residence.IsDeleted == AppConstants.NOT_DELETED);                        // ensure the residence is not soft-deleted

                // apply text query filter if provided, searching in item names and brands (case-insensitive)
                if (!string.IsNullOrWhiteSpace(query))
                {
                    string trimmedQuery = query.Trim();
                    baseQuery = baseQuery.Where(i =>i.ItemName.Contains(trimmedQuery) || (i.Brand != null && i.Brand.Contains(trimmedQuery)));
                }

                // apply category filter if provided
                if (categoryId.HasValue)
                {
                    baseQuery = baseQuery.Where(i => i.CategoryId == categoryId.Value);
                }

                // apply condition filter if provided
                if (!string.IsNullOrWhiteSpace(condition))
                {
                    baseQuery = baseQuery.Where(i => i.Condition == condition);
                }

                results = await baseQuery.OrderBy(i => i.ItemName).ToListAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error searching items for UserId:{UserId}", userId);
            }

            return results;
        }

        //
        // FUNCTION : getAllItems
        // DESCRIPTION : Returns all non-deleted items across all users with Room and Residence navigation loaded.
        //               Intended for admin views only — no userId scoping applied.
        // PARAMETERS : n/a
        // RETURNS :
        //   List<Item> - all active items ordered by ItemName
        //
        public async Task<List<Item>> getAllItems()
        {
            List<Item> items = new List<Item>();

            try
            {
                items = await dbContext.Items
                    .Include(i => i.Category)
                    .Include(i => i.Room)
                        .ThenInclude(r => r!.Residence)
                            .ThenInclude(res => res!.User)
                    .Where(i => i.IsDeleted == AppConstants.NOT_DELETED)
                    .OrderBy(i => i.ItemName)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error fetching all items (admin)");
            }

            return items;
        }

        //
        // FUNCTION : updateReceiptPath
        // DESCRIPTION : Stores the web-relative path of an uploaded receipt/photo on an existing item.
        //               Verifies ownership before saving to prevent cross-user path injection.
        // PARAMETERS :
        //   int itemId              - PK of the item to update
        //   int userId              - authenticated user — must own the item
        //   string webRelativePath  - path returned by FileUploadService.uploadItemReceipt()
        // RETURNS :
        //   bool - true if the item was found, owned, and updated successfully
        //
        public async Task<bool> updateReceiptPath(int itemId, int userId, string webRelativePath)
        {
            bool success = false;

            try
            {
                Item? item = await dbContext.Items
                    .Include(i => i.Room)
                        .ThenInclude(r => r!.Residence)
                    .FirstOrDefaultAsync(i =>
                        i.ItemId == itemId &&
                        i.IsDeleted == AppConstants.NOT_DELETED &&
                        i.Room!.IsDeleted == AppConstants.NOT_DELETED &&
                        i.Room.Residence!.UserId == userId &&
                        i.Room.Residence.IsDeleted == AppConstants.NOT_DELETED);

                if (item != null)
                {
                    item.ReceiptImagePath = webRelativePath;
                    item.UpdatedAt = DateTime.UtcNow;
                    await dbContext.SaveChangesAsync();

                    await auditLogService.writeLog(
                        userId, AppConstants.TABLE_ITEMS, itemId,
                        AppConstants.AUDIT_UPDATE, new { ReceiptImagePath = webRelativePath });

                    logger.LogInformation(
                        "Receipt path saved — ItemId:{ItemId} Path:{Path}", itemId, webRelativePath);
                    success = true;
                }
                else
                {
                    logger.LogWarning(
                        "updateReceiptPath denied — ItemId:{ItemId} not found or not owned by UserId:{UserId}",
                        itemId, userId);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating receipt path for ItemId:{ItemId}", itemId);
            }

            return success;
        }

        //
        // FUNCTION : itemExistsById
        // DESCRIPTION : Returns true if a non-deleted item with the given PK exists for ANY user.
        //               Used exclusively by the API controller for BOLA detection:
        //               if getItemById returns null but this returns true, the caller probed a resource
        //               they do not own — a Broken Object Level Authorization attempt.
        // PARAMETERS :
        //   int itemId - PK to check
        // RETURNS :
        //   bool - true if the item exists (regardless of ownership)
        //
        public async Task<bool> itemExistsById(int itemId)
        {
            bool exists = false;

            try
            {
                exists = await dbContext.Items
                    .AnyAsync(i => i.ItemId == itemId && i.IsDeleted == AppConstants.NOT_DELETED);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error checking item existence for ItemId:{ItemId}", itemId);
            }

            return exists;
        }
    }
}
