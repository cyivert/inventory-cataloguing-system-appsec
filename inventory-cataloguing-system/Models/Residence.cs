/*
* FILE : Residence.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This class defines the Residence model, which represents a user's place of residence that holds rooms and items. 
* Each residence has a unique ID, belongs to a specific user, and contains details about the residence such as address, type, year built, and square footage. 
* The Residence model also has a one-to-many relationship with the Room model, meaning that one residence can have many rooms, but each room can only belong to one residence.
*/

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using inventory_cataloguing_system.Constants;

namespace inventory_cataloguing_system.Models
{
    /*
     * CLASS : Residence
     * DESCRIPTION : Represents a user's place of residence that holds rooms and items.
     */
    public class Residence
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ResidenceId { get; set; }

        // FK back to the owning user
        [Required]
        public int UserId { get; set; }

        [Required]
        [MaxLength(AppConstants.LEN_ADDRESS_LINE1)]
        public string AddressLine1 { get; set; } = string.Empty;

        [MaxLength(AppConstants.LEN_ADDRESS_LINE2)]
        public string? AddressLine2 { get; set; }

        [Required]
        [MaxLength(AppConstants.LEN_CITY)]
        public string City { get; set; } = string.Empty;

        [Required]
        [MaxLength(AppConstants.LEN_PROVINCE)]
        public string Province { get; set; } = string.Empty;

        [Required]
        [MaxLength(AppConstants.LEN_POSTAL_CODE)]
        public string PostalCode { get; set; } = string.Empty;

        [Required]
        [MaxLength(AppConstants.LEN_COUNTRY)]
        public string Country { get; set; } = AppConstants.DEFAULT_COUNTRY;

        // Residence type (e.g. house, apartment, condo) — optional, but if provided must be within length limit
        [MaxLength(AppConstants.LEN_RESIDENCE_TYPE)]
        public string? ResidenceType { get; set; }

        public int? YearBuilt { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? SquareFootage { get; set; }

        // Soft-delete flag — true = logically deleted, hidden from all views
        [Required]
        public bool IsDeleted { get; set; } = AppConstants.NOT_DELETED;

        [Required]
        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        // Making sure that one residence can have many rooms, but each room can only belong to one residence (one-to-many relationship)
        public User? User { get; set; }
        public ICollection<Room> Rooms { get; set; } = new List<Room>();
    }
}
