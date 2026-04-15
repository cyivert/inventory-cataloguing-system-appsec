/*
* FILE : LoginViewModel.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file defines the LoginViewModel class, which is a view model used to capture user input from the login form.
*/

using System.ComponentModel.DataAnnotations;

namespace inventory_cataloguing_system.Models.ViewModels
{
    //
    // CLASS: LoginViewModel
    // DESCRIPTION: View model for user login form, capturing email and password input with validation.
    //
    public class LoginViewModel
    {
        // Email field
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        // Password field
        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;
    }
}
