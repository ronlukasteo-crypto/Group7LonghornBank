using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System;

//TODO: Change this namespace to match your project
namespace Group7LonghornBank.Models
{
    //NOTE: This is the view model used to allow the user to login
    //The user only needs teh email and password to login
    public class LoginViewModel
    {
        [Required]
        [Display(Name = "Email")]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; }

        [Display(Name = "Remember me?")]
        public bool RememberMe { get; set; }
    }

    //NOTE: This is the view model used to register a user
    //When the user registers, they only need to specify the
    //properties listed in this model
    public class RegisterViewModel
    {
        //NOTE: Here is the property for email
        [Required]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; }

        //--SADIEN--
        //D19 + Q&A #65: 10 digits, with or without common formatting ((512) 555-1234, 512-555-1234, 5125551234); no letters
        [Required(ErrorMessage = "Phone number is required")]
        [RegularExpression(@"^\(?\d{3}\)?[-. ]?\d{3}[-. ]?\d{4}$", ErrorMessage = "Phone number must be 10 digits, for example 5125551234 or (512) 555-1234.")]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; }


        //First name is provided as an example
        [Required(ErrorMessage = "First name is required.")]
        [Display(Name = "First Name")]
        public String FirstName { get; set; }

        //--SADIEN--
        //S2: the rest of the customer profile fields (all required except middle initial)
        //D19: middle initial is optional, but if given it must be exactly 1 letter
        [RegularExpression(@"^[A-Za-z]$", ErrorMessage = "Middle initial must be a single letter.")]
        [Display(Name = "Middle Initial")]
        public String? MiddleInitial { get; set; }

        [Required(ErrorMessage = "Last name is required.")]
        [Display(Name = "Last Name")]
        public String LastName { get; set; }

        [Required(ErrorMessage = "Street address is required.")]
        [Display(Name = "Street Address")]
        public String Street { get; set; }

        [Required(ErrorMessage = "City is required.")]
        [Display(Name = "City")]
        public String City { get; set; }

        //D19: state = 2 letters
        [Required(ErrorMessage = "State is required.")]
        [RegularExpression(@"^[A-Za-z]{2}$", ErrorMessage = "State must be a 2-letter abbreviation, for example TX.")]
        [Display(Name = "State")]
        public String State { get; set; }

        //D19: ZIP = 5 digits (a String, because ZIP codes can start with 0)
        [Required(ErrorMessage = "ZIP code is required.")]
        [RegularExpression(@"^\d{5}$", ErrorMessage = "ZIP code must be 5 digits.")]
        [Display(Name = "ZIP Code")]
        public String Zip { get; set; }

        //nullable so a blank date fails [Required] instead of defaulting to 1/1/0001
        //(the "must be in the past" check is in AccountController.Register)
        [Required(ErrorMessage = "Birthday is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Birthday")]
        public DateTime? Birthday { get; set; }


        //NOTE: Here is the logic for putting in a password
        [Required]
        [StringLength(100, ErrorMessage = "The {0} must be at least {2} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; }

        //--SADIEN--
        //S2: confirm password is required too (template left it optional)
        [Required(ErrorMessage = "Please confirm your password.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; }
    }

    //NOTE: This is the view model used to allow the user to
    //change their password
    public class ChangePasswordViewModel
    {
        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Current password")]
        public string OldPassword { get; set; }

        [Required]
        [StringLength(100, ErrorMessage = "The {0} must be at least {2} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "New password")]
        public string NewPassword { get; set; }

        //--SADIEN--
        //S3: confirm new password is required too (template left it optional)
        [Required(ErrorMessage = "Please confirm your new password.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm new password")]
        [Compare("NewPassword", ErrorMessage = "The new password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; }
    }

    //NOTE: This is the view model used to display basic user information
    //on the index page
    public class IndexViewModel
    {
        public bool HasPassword { get; set; }
        public String UserName { get; set; }
        public String Email { get; set; }
        public String UserID { get; set; }
    }
}
