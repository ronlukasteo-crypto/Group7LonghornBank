using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Group7LonghornBank.Models.ViewModels
{
    public class DisputeResolveViewModel
    {
        public int DisputeID { get; set; }

        [Required(ErrorMessage = "Choose Accept, Reject, or Adjust.")]
        public string? Decision { get; set; }

        [Display(Name = "Adjusted amount")]
        public decimal? AdjustedAmount { get; set; }

        [Display(Name = "Admin comment")]
        public string? AdminComment { get; set; }

        [BindNever]
        [ValidateNever]
        public Dispute Dispute { get; set; } = null!;
    }
}