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

        //--SADIEN--
        //Calculated (get-only), not stored, so they need no migration (like RegistrationSubtotal in class)

        //Spec + Q&A #3, #4: deposits of $5,000 or more need admin approval
        public const Decimal LARGE_DEPOSIT_LIMIT = 5000m;

        //Spec: the first account number is 2290000001
        public const Int64 FIRST_ACCOUNT_NUMBER = 2290000001;

        //Spec: the most a customer can contribute to an IRA
        public const Decimal IRA_CONTRIBUTION_LIMIT = 5000m;

        //D6: unqualified IRA distributions have a $3,000 maximum and a $30 fee
        public const Decimal IRA_UNQUALIFIED_MAX = 3000m;
        public const Decimal IRA_UNQUALIFIED_FEE = 30m;
        public const String IRA_FEE_DESCRIPTION = "Fee: Unqualified IRA distribution";

        //D17: "XXXXXX0003" for customer pages (only the last 4 digits show)
        [Display(Name = "Account Number")]
        public String MaskedNumber
        {
            get
            {
                String strNumber = AccountNumber.ToString();

                //account numbers are 10 digits, but pad just in case so Substring never fails
                if (strNumber.Length < 4)
                {
                    strNumber = strNumber.PadLeft(4, '0');
                }

                return "XXXXXX" + strNumber.Substring(strNumber.Length - 4);
            }
        }

        //D10 + D11: money may move only if the account is active and, for an investment (Stock)
        //account, only after an admin approved it
        public Boolean CanUse
        {
            get
            {
                if (IsActive == false)
                {
                    return false;
                }
                if (AccountType == AccountType.Stock && ApprovalStatus != Models.ApprovalStatus.Approved)
                {
                    return false;
                }
                return true;
            }
        }

        //D25: default name for a new account, which customers can rename later
        public String DefaultName
        {
            get
            {
                switch (AccountType)
                {
                    case AccountType.Checking:
                        return "Longhorn Checking";
                    case AccountType.Savings:
                        return "Longhorn Savings";
                    case AccountType.IRA:
                        return "Longhorn IRA";
                    default:
                        return "Longhorn Investment";
                }
            }
        }

        //--PRESTON--
        //D7: $10 per stock purchase, $15 per sale (per transaction, not per share)
        public const Decimal PURCHASE_FEE = 10m;
        public const Decimal SALE_FEE = 15m;

        //D9: balanced portfolio bonus is 10% of (stock value + cash)
        public const Decimal BONUS_RATE = 0.10m;

        //D9: >= 2 different Ordinary stocks, >= 1 Index Fund, >= 1 Mutual Fund (lots with shares left only).
        //Callers must Include StockHoldings -> Stock -> StockType and StockHoldings -> StockSales first.
        public Boolean IsBalanced
        {
            get
            {
                List<StockHolding> activeLots = StockHoldings.Where(h => h.SharesRemaining > 0).ToList();

                Int32 intOrdinary = activeLots.Where(h => h.Stock.StockType.TypeName == "Ordinary")
                                              .Select(h => h.StockID).Distinct().Count();
                Boolean bolIndex = activeLots.Any(h => h.Stock.StockType.TypeName == "Index Fund");
                Boolean bolMutual = activeLots.Any(h => h.Stock.StockType.TypeName == "Mutual Fund");

                return intOrdinary >= 2 && bolIndex && bolMutual;
            }
        }

        //OD1: every active Fee transaction on this account PLUS purchase fees linked by its lots that sit on
        //another account, each fee counted once (by TransactionID). Include Transactions and the lots' FeeTransaction.
        [Display(Name = "Total Fees")]
        [DisplayFormat(DataFormatString = "{0:C}")]
        public Decimal TotalFees
        {
            get
            {
                Dictionary<Int32, Decimal> fees = new Dictionary<Int32, Decimal>();

                //fees posted to this account
                foreach (Transaction transaction in Transactions.Where(t => t.TransactionType == TransactionType.Fee && t.IsActive))
                {
                    fees[transaction.TransactionID] = Math.Abs(transaction.Amount);
                }

                //purchase fees that were paid from another account
                foreach (StockHolding holding in StockHoldings)
                {
                    if (holding.FeeTransaction != null && holding.FeeTransaction.IsActive)
                    {
                        fees[holding.FeeTransaction.TransactionID] = Math.Abs(holding.FeeTransaction.Amount);
                    }
                }

                return fees.Values.Sum();
            }
        }

        //D8: value of all remaining shares at current prices; null if ANY needed price is unavailable (never use $0)
        public Decimal? GetStockValue(Dictionary<String, Group7LonghornBank.Services.StockQuote> quotes)
        {
            Decimal decTotal = 0m;

            foreach (StockHolding holding in StockHoldings)
            {
                //lots that are completely sold don't need a price
                if (holding.SharesRemaining <= 0)
                {
                    continue;
                }

                if (quotes == null || quotes.ContainsKey(holding.Stock.Ticker) == false || quotes[holding.Stock.Ticker] == null)
                {
                    return null;
                }

                decTotal += holding.SharesRemaining * quotes[holding.Stock.Ticker].Price;
            }

            return decTotal;
        }

        //D2 + Q&A #9: true if taking decTotalOut (amount plus any fees) would push the balance below $0
        public Boolean WouldOverdraw(Decimal decTotalOut)
        {
            return (Balance - decTotalOut) < 0;
        }

        //D5 + D23: IRA contributions are deposits (including the initial deposit) and transfers INTO this account.
        //Approved and Pending both count (Q&A #52); rejected and inactive ones do not. Withdrawals, fees, and
        //transfers out never count. Callers must .Include(a => a.Transactions) first.
        [Display(Name = "Contributions")]
        [DisplayFormat(DataFormatString = "{0:C}")]
        public Decimal IraContributions
        {
            get
            {
                return Transactions
                    .Where(t => t.IsActive == true
                             && t.ApprovalStatus != Models.ApprovalStatus.Rejected
                             && (t.TransactionType == TransactionType.Deposit
                                 || (t.TransactionType == TransactionType.Transfer && t.Amount > 0)))
                    .Sum(t => t.Amount);
            }
        }

        //Room left under the $5,000 limit, never below $0
        [Display(Name = "Remaining Contribution Room")]
        [DisplayFormat(DataFormatString = "{0:C}")]
        public Decimal RemainingIraContribution
        {
            get
            {
                Decimal decRemaining = IRA_CONTRIBUTION_LIMIT - IraContributions;
                if (decRemaining < 0)
                {
                    decRemaining = 0;
                }
                return decRemaining;
            }
        }

        //Spec: transfer dropdowns show account name, masked number, and current balance
        public String DropdownText
        {
            get { return AccountName + " | " + MaskedNumber + " | " + Balance.ToString("C"); }
        }

        //D11: inactive accounts stay visible and are labeled "Inactive"
        [Display(Name = "Status")]
        public String StatusText
        {
            get
            {
                if (IsActive)
                {
                    return "Active";
                }
                return "Inactive";
            }
        }
    }
}
