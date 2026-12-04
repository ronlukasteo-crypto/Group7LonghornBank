using System.ComponentModel.DataAnnotations;

namespace Group7LonghornBank.Models.ViewModels
{
    public class EmployeeCreateViewModel
    {
        [Required]
        [Display(Name = "First name")]
        public string FirstName { get; set; } = "";

        //--SADIEN-- (S8 fix) D19 validation, same patterns as EditProfileViewModel
        [RegularExpression(@"^[A-Za-z]$", ErrorMessage = "Middle initial must be a single letter.")]
        [Display(Name = "Middle initial")]
        public string? MiddleInitial { get; set; }

        [Required]
        [Display(Name = "Last name")]
        public string LastName { get; set; } = "";

        [Required]
        public string Street { get; set; } = "";

        [Required]
        public string City { get; set; } = "";

        [Required]
        [RegularExpression(@"^[A-Za-z]{2}$", ErrorMessage = "State must be a 2-letter abbreviation, for example TX.")]
        public string State { get; set; } = "";

        [Required]
        [RegularExpression(@"^\d{5}$", ErrorMessage = "ZIP code must be 5 digits.")]
        [Display(Name = "ZIP code")]
        public string Zip { get; set; } = "";

        [Required]
        [RegularExpression(@"^\(?\d{3}\)?[-. ]?\d{3}[-. ]?\d{4}$", ErrorMessage = "Phone number must be 10 digits, for example 5125551234 or (512) 555-1234.")]
        [Display(Name = "Phone number")]
        public string PhoneNumber { get; set; } = "";

        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Choose Employee or Admin.")]
        public string Role { get; set; } = "";
    }
}