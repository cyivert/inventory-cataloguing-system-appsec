/*
* FILE : Room.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This class defines the Room model, which represents a physical room inside a Residence. Each room has a unique ID, belongs 
* to a specific residence, and contains details about the room such as name, floor level, and notes. The Room model also has
* a one-to-many relationship with the Item model, meaning that one room can have many items, but each item can only belong to one room.
*/

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using inventory_cataloguing_system.Constants;

namespace inventory_cataloguing_system.Models
{
    /*
     * CLASS : Room
     * DESCRIPTION : Represents a physical room inside a Residence.
     *               FloorLevel uses integer convention: 0=basement, 1=ground, 2+=upper.
     */
    public class Room
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int RoomId { get; set; }

        // FK to the parent residence
        [Required]
        public int ResidenceId { get; set; }

        [Required]
        [MaxLength(AppConstants.LEN_ROOM_NAME)]
        public string RoomName { get; set; } = string.Empty;

        // 0 = basement, 1 = ground floor, 2+ = upper floors
        public int? FloorLevel { get; set; }

        [MaxLength(AppConstants.LEN_NOTES)]
        public string? Notes { get; set; }

        [Required]
        public bool IsDeleted { get; set; } = AppConstants.NOT_DELETED;

        [Required]
        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        // making sure that each room belongs to one residence, but one residence can have many rooms (many-to-one relationship)
        public Residence? Residence { get; set; }
        public ICollection<Item> Items { get; set; } = new List<Item>();
    }
}
