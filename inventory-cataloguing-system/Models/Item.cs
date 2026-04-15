/*
* FILE : Item.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This class defines the Item model, which represents an item in the inventory. Each item has a unique ID, belongs to a specific room,
*/

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using inventory_cataloguing_system.Constants;

namespace inventory_cataloguing_system.Models
{
    /*
     * CLASS : Item
     * DESCRIPTION : This class represents an item in the inventory. Each item has a unique ID, belongs to a specific room, 
     *               and can optionally belong to a category. It also contains details about the item such as name, brand, model number, purchase information,
     *               condition, and description.
     */
    public class Item
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ItemId { get; set; }

        // FK to the parent room
        [Required]
        public int RoomId { get; set; }

        // FK to category — nullable (SET NULL on category delete)
        public int? CategoryId { get; set; }

        [Required]
        [MaxLength(AppConstants.LEN_ITEM_NAME)]
        public string ItemName { get; set; } = string.Empty;

        [MaxLength(AppConstants.LEN_BRAND)]
        public string? Brand { get; set; }

        [MaxLength(AppConstants.LEN_MODEL_NUMBER)]
        public string? ModelNumber { get; set; }

        [MaxLength(AppConstants.LEN_SERIAL_NUMBER)]
        public string? SerialNumber { get; set; }

        public DateTime? PurchaseDate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? PurchasePrice { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? EstimatedValue { get; set; }

        // Constrained to: new / good / fair / poor
        [Required]
        [MaxLength(AppConstants.LEN_CONDITION)]
        public string Condition { get; set; } = string.Empty;

        [MaxLength(AppConstants.LEN_DESCRIPTION)]
        public string? Description { get; set; }

        // Relative path under wwwroot where the receipt/photo is stored (e.g. "uploads/items/guid.jpg")
        // Null when no file has been uploaded for this item.
        [MaxLength(AppConstants.LEN_FILE_PATH)]
        public string? ReceiptImagePath { get; set; }

        [Required]
        public bool IsDeleted { get; set; } = AppConstants.NOT_DELETED;

        [Required]
        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        // making sure that each item belongs to one room, but one room can have many items (many-to-one relationship)
        public Room? Room { get; set; }
        public Category? Category { get; set; }
    }
}
