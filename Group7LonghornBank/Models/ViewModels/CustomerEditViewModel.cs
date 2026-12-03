using System.ComponentModel.DataAnnotations;

namespace Group7LonghornBank.Models.ViewModels
{
    public class CustomerEditViewModel
    {
        public string Id { get; set; } = "";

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
    }
}