/*
* FILE : ResidenceSummaryViewModel.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file defines the ResidenceSummaryViewModel class, which is a view model used to summarize residence information for display in the UI.
*/

namespace inventory_cataloguing_system.Models.ViewModels
{
    //
    // CLASS : ResidenceSummaryViewModel
    // DESCRIPTION : View model for summarizing residence information, including room count, total item count, and total estimated value.
    //
    public class ResidenceSummaryViewModel
    {
        public Residence Residence { get; set; } = new Residence();
        public int RoomCount { get; set; }
        public int TotalItemCount { get; set; }
        public decimal TotalEstimatedValue { get; set; }
        public List<Room> Rooms { get; set; } = new List<Room>();
    }
}
