using System.ComponentModel.DataAnnotations;

namespace Group7LonghornBank.Models.ViewModels
{
    public class EmployeeCreateViewModel
    {
        [Required]
        [Display(Name = "First name")]
        public string FirstName { get; set; } = "";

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
        public string State { get; set; } = "";

        [Required]
        [Display(Name = "ZIP code")]
        public string Zip { get; set; } = "";

        [Required]
        [Phone]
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