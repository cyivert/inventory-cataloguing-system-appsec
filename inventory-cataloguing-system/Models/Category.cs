/*
* FILE : Category.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This class defines the Category model, which represents a category that items can belong to. Each category has a unique ID, a name, and an optional description.
*/

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using inventory_cataloguing_system.Constants;

namespace inventory_cataloguing_system.Models
{
    /*
     * CLASS : Category
     * DESCRIPTION : This class represents a category that items can belong to. Each category has a unique ID, a name, and an optional description.
     */
    public class Category
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CategoryId { get; set; }

        [Required]
        [MaxLength(AppConstants.LEN_ROOM_NAME)] // 50 chars
        public string Name { get; set; } = string.Empty;

        [MaxLength(AppConstants.LEN_ADDRESS_LINE2)] // 200 chars
        public string? Description { get; set; }

        // Make sure that one category can have many items, but each item can only belong to one category (one-to-many relationship)
        public ICollection<Item> Items { get; set; } = new List<Item>();
    }
}
