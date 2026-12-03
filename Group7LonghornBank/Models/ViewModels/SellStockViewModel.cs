//Name: Preston Tu
//Date: 12/02/2026
//Description: Stock sale form and purchase lot details (Longhorn Bank, Team 7)

//--PRESTON--
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Group7LonghornBank.Services;

namespace Group7LonghornBank.Models
{
    //--PRESTON--
    //Page data only: no DbSet, stored model change, or migration.
    public class SellStockViewModel
    {
        [Range(1, Int32.MaxValue)]
        public Int32 PortfolioID { get; set; }

        [Required(ErrorMessage = "Please choose a stock you own.")]
        [Display(Name = "Stock")]
        public Int32? StockID { get; set; }

        [Required(ErrorMessage = "Please enter the number of shares.")]
        [Range(1, Int32.MaxValue, ErrorMessage = "Please enter at least one whole share.")]
        [Display(Name = "Shares to Sell")]
        public Int32? Shares { get; set; }

        [Required(ErrorMessage = "Please enter a sale date.")]
        [DataType(DataType.Date)]
        [Display(Name = "Sale Date")]
        public DateTime? SaleDate { get; set; }

        public String? Comments { get; set; }

        //--PRESTON--
        //Protected quote and review tokens carry authenticated facts across the two POST actions.
        public Dictionary<Int32, String> DisplayedQuotes { get; set; } = new Dictionary<Int32, String>();
        public String? ReviewToken { get; set; }

        //--PRESTON--
        //Display facts are loaded by the controller, never trusted as posted order data.
        [BindNever, ValidateNever]
        public Account Portfolio { get; set; } = null!;
        [BindNever, ValidateNever]
        public List<StockHolding> Holdings { get; set; } = new List<StockHolding>();
        [BindNever]
        public Dictionary<String, StockQuote> Quotes { get; set; } = new Dictionary<String, StockQuote>();
        [BindNever, ValidateNever]
        public StockHolding? Holding { get; set; }
        [BindNever]
        public Decimal? PriceChange { get; set; }
        [BindNever]
        public Decimal? PriceChangePercent { get; set; }
        [BindNever]
        public Decimal? RemainingGainLoss { get; set; }
        [BindNever]
        public Boolean CanTrade { get; set; }

        //--PRESTON--
        //The controller builds the FIFO allocation and summary; browser totals are ignored.
        [BindNever, ValidateNever]
        public List<StockSale> SaleLots { get; set; } = new List<StockSale>();
        [BindNever]
        public String SelectedStockName { get; set; } = "";
        [BindNever]
        public Int64 SharesAvailable { get; set; }
        [BindNever]
        public Int64 SharesRemainingAfter { get; set; }
        [BindNever]
        public Decimal CurrentPrice { get; set; }
        [BindNever]
        public Decimal Proceeds { get; set; }
        [BindNever]
        public Decimal FifoCost { get; set; }
        [BindNever]
        public Decimal NetProfit { get; set; }
        [BindNever]
        public Decimal CashAfter { get; set; }
    }
}
