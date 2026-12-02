using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Group7LonghornBank.Models
{
    public class Transaction
    {
        // doubles as the transaction number shown to users
        [Display(Name = "Transaction #")]
        public int TransactionID { get; set; }

        public int AccountID { get; set; }
        public Account Account { get; set; } = null!;

        // Only the two halves of a transfer fill this in
        [Display(Name = "Linked Transaction #")]
        public int? LinkedTransactionID { get; set; }
        [ForeignKey(nameof(LinkedTransactionID))]
        public Transaction? LinkedTransaction { get; set; }

        // Seeded exactly as in the CSV, sign included (Decision D6)
        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:C}")]
        public decimal Amount { get; set; }

        [Display(Name = "Date")]
        [DisplayFormat(DataFormatString = "{0:MM/dd/yyyy}")]
        public DateTime? TransactionDate { get; set; }

        [Display(Name = "Type")]
        public TransactionType TransactionType { get; set; }

        public String? Description { get; set; }

        [Display(Name = "Approval Status")]
        public ApprovalStatus ApprovalStatus { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }

        public String? Comments { get; set; }

        public List<Dispute> Disputes { get; set; } = new List<Dispute>();

        // Calculated (not stored): status of the newest dispute, or null if none (Decision D10)
        [Display(Name = "Dispute Status")]
        public DisputeStatus? CurrentDisputeStatus
        {
            get
            {
                Dispute? newest = Disputes.OrderByDescending(d => d.DisputeID).FirstOrDefault();
                return newest?.DisputeStatus;
            }
        }

        //--LUKAS--
        //Seed amounts have mixed signs (CLAUDE.md 3.1), so never decide direction from the sign alone.
        //Withdraw and Fee always take money out. Transfer takes money out only when its Amount is negative.
        //Deposit (and the Bonus type, once it exists) never take money out.
        public Boolean IsMoneyOut
        {
            get
            {
                if (TransactionType == TransactionType.Withdraw || TransactionType == TransactionType.Fee)
                {
                    return true;
                }
                if (TransactionType == TransactionType.Transfer)
                {
                    return Amount < 0;
                }
                return false;
            }
        }

        //Amount from the account's point of view: negative = money leaves, positive = money arrives (D24)
        [Display(Name = "Amount")]
        [DisplayFormat(DataFormatString = "{0:C}")]
        public Decimal SignedAmount
        {
            get
            {
                Decimal decAbsolute = Math.Abs(Amount);

                if (IsMoneyOut)
                {
                    return -decAbsolute;
                }
                return decAbsolute;
            }
        }
    }
}
