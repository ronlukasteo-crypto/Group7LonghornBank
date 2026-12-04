using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Group7LonghornBank.Models
{
    public class AssistantViewModel
    {
        [Required(ErrorMessage = "Describe the transfer or purchase you want to review.")]
        [StringLength(500)]
        [Display(Name = "Transaction request")]
        public string Request { get; set; } = "";

        [BindNever]
        public string? Message { get; set; }

        [BindNever]
        public Account? FromAccount { get; set; }

        [BindNever]
        public Account? ToAccount { get; set; }

        [BindNever]
        public decimal? Amount { get; set; }

        [BindNever]
        public Stock? Security { get; set; }

        [BindNever]
        public int? Shares { get; set; }

        [BindNever]
        public int? PortfolioId { get; set; }
    }
}
