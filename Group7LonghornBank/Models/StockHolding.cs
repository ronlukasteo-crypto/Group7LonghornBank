using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Group7LonghornBank.Models
{
    // One row per purchase; never edited after it's created
    public class StockHolding
    {
        [Display(Name = "Holding #")]
        public int StockHoldingID { get; set; }

        public int AccountID { get; set; }
        public Account Account { get; set; } = null!;

        public int StockID { get; set; }
        public Stock Stock { get; set; } = null!;

        // Two foreign keys to Transaction, so each gets an explicit [ForeignKey].
        // Transaction has no collection back to StockHolding, which avoids ambiguity.
        [Display(Name = "Purchase Transaction #")]
        public int PurchaseTransactionID { get; set; }
        [ForeignKey(nameof(PurchaseTransactionID))]
        public Transaction PurchaseTransaction { get; set; } = null!;

        [Display(Name = "Fee Transaction #")]
        public int FeeTransactionID { get; set; }
        [ForeignKey(nameof(FeeTransactionID))]
        public Transaction FeeTransaction { get; set; } = null!;

        [Display(Name = "Shares Purchased")]
        public int SharesPurchased { get; set; }

        // price per share
        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:C}")]
        [Display(Name = "Purchase Price")]
        public decimal PurchasePrice { get; set; }

        [Display(Name = "Purchase Date")]
        [DisplayFormat(DataFormatString = "{0:MM/dd/yyyy}")]
        public DateTime PurchaseDate { get; set; }

        public List<StockSale> StockSales { get; set; } = new List<StockSale>();

        // Calculated (not stored): shares bought minus shares sold from this lot
        [Display(Name = "Shares Remaining")]
        public int SharesRemaining
        {
            get { return SharesPurchased - StockSales.Sum(s => s.SharesSold); }
        }
    }
}
