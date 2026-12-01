using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Group7LonghornBank.Models
{
    public class Dispute
    {
        [Display(Name = "Dispute #")]
        public int DisputeID { get; set; }

        [Display(Name = "Transaction #")]
        public int TransactionID { get; set; }
        public Transaction Transaction { get; set; } = null!;

        // Two foreign keys to AppUser: [ForeignKey] here, [InverseProperty] on AppUser
        public string SubmittedByUserID { get; set; } = String.Empty;
        [ForeignKey(nameof(SubmittedByUserID))]
        public AppUser SubmittedBy { get; set; } = null!;

        // empty while the status is Submitted
        public string? ResolvedByUserID { get; set; }
        [ForeignKey(nameof(ResolvedByUserID))]
        public AppUser? ResolvedBy { get; set; }

        [Required]
        [Display(Name = "Customer Comment")]
        public String CustomerComment { get; set; } = String.Empty;

        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:C}")]
        [Display(Name = "Correct Amount")]
        public decimal CorrectAmount { get; set; }

        [Display(Name = "Delete Requested")]
        public bool DeleteRequested { get; set; }

        [Display(Name = "Status")]
        public DisputeStatus DisputeStatus { get; set; }

        [Display(Name = "Admin Comment")]
        public String? AdminComment { get; set; }
    }
}
