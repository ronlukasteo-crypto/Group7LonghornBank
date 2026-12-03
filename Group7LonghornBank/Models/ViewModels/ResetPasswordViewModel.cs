using System.ComponentModel.DataAnnotations;

namespace Group7LonghornBank.Models.ViewModels
{
    public class ResetPasswordViewModel
    {
        public string Id { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "New password")]
        public string NewPassword { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "The passwords must match.")]
        [Display(Name = "Confirm new password")]
        public string ConfirmPassword { get; set; } = "";
    }
}