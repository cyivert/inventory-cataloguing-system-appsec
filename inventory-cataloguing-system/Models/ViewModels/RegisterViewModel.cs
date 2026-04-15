/*
* FILE : RegisterViewModel.cs
* PROJECT : Secure Client–Server Application
* PROGRAMMER : Cy Iver Torrefranca
* DESCRIPTION :
* This file defines the RegisterViewModel class, which is a view model used to capture user input from the registration form. 
* It includes properties for first name, last name, email, password, and confirm password, along with data annotations for validation.
* The view model ensures that all required fields are filled out correctly and that the password meets complexity requirements before allowing the user to register an account.
*/

/*
 * NOTES:
 * [Required] - Ensures that the field is not left empty.
 * [MaxLength] - Sets a maximum length for string fields to prevent excessively long input.
 * [Display] - Specifies the display name for the field in the UI.
 * [RegularExpression] - Validates the password against a regex pattern to enforce complexity requirements.
 * [DataType(DataType.Password)] - Indicates that the field should be treated as a password (e.g., masked input).
 */

using System.ComponentModel.DataAnnotations;
using inventory_cataloguing_system.Constants;

namespace inventory_cataloguing_system.Models.ViewModels
{
    //
    // CLASS : RegisterViewModel()
    // DESCRIPTION : View model for user registration form, capturing user input and enforcing validation rules.
    //
    public class RegisterViewModel
    {
        // First name field
        [Required(ErrorMessage  = "First name is required.")]
        [MaxLength(AppConstants.LEN_NAME, ErrorMessage = "First name cannot be more than 50 characters" )]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        // Last name field
        [Required(ErrorMessage = "Last name is required.")]
        [MaxLength(AppConstants.LEN_NAME, ErrorMessage = "Last name cannot be more than 50 characters")]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        // Email field
        [Required(ErrorMessage = "Email is required.")]
        [MaxLength(AppConstants.LEN_EMAIL, ErrorMessage = "Email cannot be more than 256 characters")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        // Password field
        [Required(ErrorMessage = "Password is required.")]
        [RegularExpression(
            AppConstants.PASSWORD_REGEX, ErrorMessage = "Password must be at least 8 characters long and include at least one uppercase letter, one lowercase letter, one digit, and one special character.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        // Confirm password field
        [Required(ErrorMessage = "Please confirm your password.")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Passwords do not match.")]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
