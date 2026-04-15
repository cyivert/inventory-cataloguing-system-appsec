/*
* FILE : ItemFromViewModel
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file defines the ItemFromViewModel class, which is a view model used to capture user input from the item creation/edit form.
*/

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using inventory_cataloguing_system.Constants;

// Custom validation attribute to prevent future dates
public class NoPastOrFutureDateAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is DateTime date && date.Date > DateTime.Today)
        {
            return new ValidationResult(ErrorMessage);
        }
        return ValidationResult.Success;
    }
}

namespace inventory_cataloguing_system.Models.ViewModels
{
    //
    // CLASS : ItemFromViewModel
    // DESCRIPTION : View model for item form, used to capture user input when creating or editing an item.
    //
    public class ItemFormViewModel
    {
        public int ItemId { get; set; }

        [Required]
        public int RoomId { get; set; }
        public int ResidenceId { get; set; }

        // Item name field
        [Required(ErrorMessage = "Item name is required.")]
        [MaxLength(AppConstants.LEN_ITEM_NAME)]
        [Display(Name = "Item Name")]
        public string ItemName { get; set; } = string.Empty;

        // Condition field
        [Required(ErrorMessage = "Condition is required.")]
        [MaxLength(AppConstants.LEN_CONDITION)]
        public string Condition { get; set; } = string.Empty;

        // Category list for dropdown
        public int? CategoryId { get; set; }

        // Brand field
        [MaxLength(AppConstants.LEN_BRAND)]
        public string? Brand { get; set; }

        // Model number field
        [MaxLength(AppConstants.LEN_MODEL_NUMBER)]
        [Display(Name = "Model Number")]
        public string? ModelNumber { get; set; }

        // Serial number field
        [MaxLength(AppConstants.LEN_SERIAL_NUMBER)]
        [Display(Name = "Serial Number")]
        public string? SerialNumber { get; set; }

        // Date of purchase field
        [DataType(DataType.Date)]
        [Display(Name = "Purchase Date")]
        [NoPastOrFutureDate(ErrorMessage = "Purchase date cannot be in the future.")]
        public DateTime? PurchaseDate { get; set; }

        // Purchase price field
        [Range(0, 9999999.99, ErrorMessage = "Enter a valid purchase price")]
        [DataType(DataType.Currency)]
        [Display(Name = "Purchase Price ($)")]
        public decimal? PurchasePrice { get; set; }

        // Estimated value field
        [Range(0, 9999999.99, ErrorMessage = "Enter a valid estimated value")]
        [DataType(DataType.Currency)]
        [Display(Name = "Estimated Replacement Value ($)")]
        public decimal? EstimatedValue { get; set; }

        // Description field
        [MaxLength(AppConstants.LEN_DESCRIPTION)]
        public string? Description { get; set; }

        // Category dropdown list
        public List<SelectListItem> CategoryList { get; set; } = new List<SelectListItem>();
        public List<SelectListItem> ConditionList { get; set; } = new List<SelectListItem>();

    }
}
