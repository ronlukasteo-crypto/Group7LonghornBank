using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Group7LonghornBank.Models
{
    // One row per lot touched by a sale (no seed rows)
    public class StockSale
    {
        [Display(Name = "Sale #")]
        public int StockSaleID { get; set; }

        [Display(Name = "Holding #")]
        public int StockHoldingID { get; set; }
        public StockHolding StockHolding { get; set; } = null!;

        [Display(Name = "Sale Transaction #")]
        public int SaleTransactionID { get; set; }
        [ForeignKey(nameof(SaleTransactionID))]
        public Transaction SaleTransaction { get; set; } = null!;

        [Display(Name = "Fee Transaction #")]
        public int SaleFeeTransactionID { get; set; }
        [ForeignKey(nameof(SaleFeeTransactionID))]
        public Transaction SaleFeeTransaction { get; set; } = null!;

        [Display(Name = "Shares Sold")]
        public int SharesSold { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:C}")]
        [Display(Name = "Sale Price")]
        public decimal SalePrice { get; set; }

        [Display(Name = "Sale Date")]
        [DisplayFormat(DataFormatString = "{0:MM/dd/yyyy}")]
        public DateTime SaleDate { get; set; }
    }
}
