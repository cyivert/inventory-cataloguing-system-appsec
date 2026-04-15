/*
* FILE : RoomFormViewModel.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file defines the RoomFormViewModel class, which is a view model used to capture user input from the room creation/edit form.
*/

using System.ComponentModel.DataAnnotations;
using inventory_cataloguing_system.Constants;

namespace inventory_cataloguing_system.Models.ViewModels
{
    //
    // CLASS : RoomFormViewModel
    // DESCRIPTION : View model for room form, used to capture user input when creating or editing a room.
    //
    public class RoomFormViewModel
    {
        public int RoomId { get; set; }

        // ResidenceId is required to associate the room with a residence, but it is not user-editable (hidden field in form)
        [Required]
        public int ResidenceId { get; set; }

        // Room name field
        [Required(ErrorMessage = "Room name is required.")]
        [MaxLength(AppConstants.LEN_ROOM_NAME, ErrorMessage = "Room name cannot be more than 100 characters.")]
        public string RoomName { get; set; } = string.Empty;

        // Floor level
        [Range(0, 99, ErrorMessage ="Floor level must be range 0 - 99.")]
        [Display(Name = "Floor Level (0=basement, 1=ground, 2+=upper)")]
        public int? FloorLevel { get; set; }

        // Notes field (optional)
        [MaxLength(AppConstants.LEN_NOTES)]
        public string? Notes { get; set; }
    }
}
