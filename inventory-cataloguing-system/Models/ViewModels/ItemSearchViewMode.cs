/*
* FILE : ItemSearchViewMode.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file defines the ItemSearchViewMode class, which is a view model used to capture user input for item search queries and to display search results.
*/

using Microsoft.AspNetCore.Mvc.Rendering;
using inventory_cataloguing_system.Models;

namespace inventory_cataloguing_system.Models.ViewModels
{
    //
    // CLASS: ItemSearhcViewMode
    // DESCRIPTION: View model for item search results, used to display search results and capture user input for item search queries.
    //
    public class ItemSearchViewModel
    {
        // Search query and filter inputs from the user
        public string? SearchQuery { get; set; }                    // search query on ItemName or Brand
        public int? CategoryId { get; set; }                        // filter by category
        public string? Condition { get; set; }                      // filter by condition

        // Results to display
        public List<Item> Results { get; set; } = new List<Item>();

        // Dropdown options for category and condition filters
        public List<SelectListItem> CategoryList { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> ConditionList { get; set; } = new List<SelectListItem>();
    }
}
