using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Group7LonghornBank.Models.ViewModels
{
    public class DisputeCreateViewModel
    {
        public int TransactionID { get; set; }

        [Required(ErrorMessage = "Enter a comment explaining the dispute.")]
        [Display(Name = "Customer comment")]
        public string? CustomerComment { get; set; }

        [Required(ErrorMessage = "Enter the correct amount.")]
        [Display(Name = "Correct amount")]
        public decimal? CorrectAmount { get; set; }

        [Required(ErrorMessage = "Choose Yes or No.")]
        [Display(Name = "Should this transaction be deleted?")]
        public bool? DeleteRequested { get; set; }

        [BindNever]
        [ValidateNever]
        public Transaction Transaction { get; set; } = null!;

        [BindNever]
        public bool Submitted { get; set; }
    [Display(Name = "Briefly describe the problem")]
public string? DraftProblem { get; set; }

[BindNever]
public bool HasAiDraft { get; set; }
    }
}