//Name: Sadien Hirzallah
//Date: 12/02/2026
//Description: Fields a signed-in user may change on their own profile (Longhorn Bank, Team 7)

using System.ComponentModel.DataAnnotations;

//View models live in Models/ViewModels but use the Models namespace (HW4 rule)
namespace Group7LonghornBank.Models
{
    //--SADIEN--
    //S3: customers may edit name, address, and phone. Employees/admins may edit only address and phone
    //(the controller ignores the name fields for them). Email and birthday are never editable, so they
    //are not in this view model at all; the controller shows them with ViewBag instead.
    public class EditProfileViewModel
    {
        [Required(ErrorMessage = "First name is required.")]
        [Display(Name = "First Name")]
        public String FirstName { get; set; }

        //D19: optional, but if given it must be exactly 1 letter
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

        //D19: ZIP = 5 digits
        [Required(ErrorMessage = "ZIP code is required.")]
        [RegularExpression(@"^\d{5}$", ErrorMessage = "ZIP code must be 5 digits.")]
        [Display(Name = "ZIP Code")]
        public String Zip { get; set; }

        //D19 + Q&A #65: 10 digits, with or without common formatting
        [Required(ErrorMessage = "Phone number is required.")]
        [RegularExpression(@"^\(?\d{3}\)?[-. ]?\d{3}[-. ]?\d{4}$", ErrorMessage = "Phone number must be 10 digits, for example 5125551234 or (512) 555-1234.")]
        [Display(Name = "Phone Number")]
        public String PhoneNumber { get; set; }
    }
}
