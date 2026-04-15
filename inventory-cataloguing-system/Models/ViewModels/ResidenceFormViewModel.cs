/*
* FILE : ResidenceFormViewModel.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file defines the ResidenceFormViewModel class, which is a view model used to capture user input from the residence form.
*/

using System.ComponentModel.DataAnnotations;
using inventory_cataloguing_system.Constants;

namespace inventory_cataloguing_system.Models.ViewModels
{
    //
    // CLASS : ResidenceFormViewModel
    // DESCRIPTION : This view model is used to capture user input from the residence form, which is used for both creating and editing residences.
    //
    public class ResidenceFormViewModel
    {
        public int ResidenceId { get; set; }

        // Address Line 1 field
        [Required(ErrorMessage = "Address line 1 is requred.")]
        [MaxLength(AppConstants.LEN_ADDRESS_LINE1)]
        [Display(Name = "Address Line 1")]
        public string AddressLine1 { get; set; } = string.Empty;

        // Address Line 2 field
        [MaxLength(AppConstants.LEN_ADDRESS_LINE2)]
        [Display(Name = "Address Line 2 (optional)")]
        public string? AddressLine2 { get; set; }

        // City field
        [Required(ErrorMessage = "City is required.")]
        [MaxLength(AppConstants.LEN_CITY)]
        public string City { get; set; } = string.Empty;

        // Province field
        [Required(ErrorMessage = "Province is required.")]
        [MaxLength(AppConstants.LEN_PROVINCE)]
        public string Province { get; set; } = string.Empty;

        // Postal code field
        [Required(ErrorMessage = "Postal code is required.")]
        [MaxLength(AppConstants.LEN_POSTAL_CODE)]
        [RegularExpression(AppConstants.POSTAL_CODE_REGEX, ErrorMessage = "Postal code must be in the format A1A 1A1.")]
        public string PostalCode { get; set; } = string.Empty;

        // Country field
        [Required(ErrorMessage = "Country is required.")]
        [MaxLength(AppConstants.LEN_COUNTRY)]
        public string Country { get; set; } = string.Empty;

        // Residence type field (optional)
        [MaxLength(AppConstants.LEN_RESIDENCE_TYPE)]
        [Display(Name = "Residence Type (optional)")]
        public string? ResidenceType { get; set; }

        // Year built field (optional)
        [Range(1800, 2100, ErrorMessage = "Year built must be between 1800 and 2100.")]
        [Display(Name = "Year Built (optional)")]
        public int? YearBuilt { get; set; }

        // Square ft^2 field (optional)
        [Range(0, 100000, ErrorMessage = "Square footage must be between 0 and 100,000.")]
        [Display(Name = "Square ft^2 (optional)")]
        public decimal? SquareFootage { get; set; }
    }
}
