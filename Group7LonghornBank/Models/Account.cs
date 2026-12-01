using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Group7LonghornBank.Models
{
    [Index(nameof(AccountNumber), IsUnique = true)]
    public class Account
    {
        // internal key only; customers see AccountNumber
        public int AccountID { get; set; }

        // long because 2,290,000,001 is bigger than the largest int (2,147,483,647)
        [Display(Name = "Account Number")]
        public long AccountNumber { get; set; }

        [Required]
        [Display(Name = "Account Name")]
        public String AccountName { get; set; } = String.Empty;

        [Display(Name = "Account Type")]
        public AccountType AccountType { get; set; }

        // Stored, not calculated (Decision D2): seeded balances can't be rebuilt from transactions
        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:C}")]
        public decimal Balance { get; set; }

        // null = this account doesn't need approval (Decision D4)
        [Display(Name = "Approval Status")]
        public ApprovalStatus? ApprovalStatus { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }

        // Owner. [ForeignKey] on the dependent side; AppUser has the matching [InverseProperty].
        public string UserID { get; set; } = String.Empty;
        [ForeignKey(nameof(UserID))]
        public AppUser User { get; set; } = null!;

        // Admin who approved the account (Decision D3); null if no approval was needed
        public string? ReviewedByUserID { get; set; }
        [ForeignKey(nameof(ReviewedByUserID))]
        public AppUser? ReviewedBy { get; set; }

        public List<Transaction> Transactions { get; set; } = new List<Transaction>();
        public List<StockHolding> StockHoldings { get; set; } = new List<StockHolding>();
    }
}
