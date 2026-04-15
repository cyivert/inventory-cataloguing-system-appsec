/*
* FILE : IItemService.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file defines the IItemService interface, which specifies the contract for item management services in the inventory cataloguing system.
*/

using inventory_cataloguing_system.Models;
using inventory_cataloguing_system.Models.ViewModels;
using Microsoft.EntityFrameworkCore.Query;

namespace inventory_cataloguing_system.Services.Interfaces
{
    //
    // CLASS : IItemService
    // DESCRIPTION : This interface defines the contract for item management services, including methods for retrieving, creating, updating, and deleting items, as well as searching for items based on various criteria.
    //
    public interface IItemService
    {
        // Define the methods for item management
        Task<List<Item>> getItemsByRoom(int roomId, int userId);

        // This method retrieves an item by its ID and the user ID to ensure that the item belongs to the user.
        Task<Item?> getItemById(int itemId, int userId);

        // This method creates a new item based on the provided ItemFromViewModel and associates it with the specified user ID. It returns the created Item object.
        Task<Item> createItem(ItemFormViewModel model, int userId);

        // This method updates an existing item based on the provided ItemFromViewModel and the user ID to ensure that the item belongs to the user. It returns a boolean indicating whether the update was successful.
        Task<bool> updateItem(ItemFormViewModel model, int userId);

        // This method performs a soft delete of an item by setting its IsDeleted flag to true.
        // It takes the item ID and user ID to ensure that the item belongs to the user. It returns a boolean indicating whether the soft delete was successful.
        Task<bool> softDeleteItem(int itemId, int userId);

        // This method searches for items based on the provided search criteria (query, categoryId, condition) and the user ID to ensure that only items belonging
        // to the user are returned. It returns a list of items that match the search criteria.
        Task<List<Item>> searchItems(int userId, string? query, int? categoryId, string? condition);

        // Returns all non-deleted items across all users with room/residence navigation loaded. Admin use only.
        Task<List<Item>> getAllItems();

        // Stores the uploaded file path on an existing item. Checks ownership before saving.
        Task<bool> updateReceiptPath(int itemId, int userId, string webRelativePath);

        // BOLA detection helper: returns true if a non-deleted item with this PK exists for ANY user.
        // Used by the API controller to distinguish "item not found" from "item not yours" (BOLA probe).
        Task<bool> itemExistsById(int itemId);
    }
}
