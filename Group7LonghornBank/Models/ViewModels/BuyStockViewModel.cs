//Name: Preston Tu
//Date: 12/02/2026
//Description: Stock purchase form inputs and current securities (Longhorn Bank, Team 7)

//--PRESTON--
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Group7LonghornBank.Services;

namespace Group7LonghornBank.Models
{
    //--PRESTON--
    //Form data only; this view model has no database table or migration.
    public class BuyStockViewModel
    {
        [Range(1, Int32.MaxValue, ErrorMessage = "Please specify an investment account.")]
        public Int32 PortfolioID { get; set; }

        [Required(ErrorMessage = "Please choose a stock.")]
        [Range(1, Int32.MaxValue, ErrorMessage = "Please choose a stock.")]
        [Display(Name = "Stock")]
        public Int32? StockID { get; set; }

        [Required(ErrorMessage = "Please enter the number of shares.")]
        [Range(1, Int32.MaxValue, ErrorMessage = "Please enter at least one whole share.")]
        [Display(Name = "Shares")]
        public Int32? Shares { get; set; }

        [Required(ErrorMessage = "Please choose a funding account.")]
        [Range(1, Int32.MaxValue, ErrorMessage = "Please choose a funding account.")]
        [Display(Name = "Funding Account")]
        public Int32? FundingAccountID { get; set; }

        [Required(ErrorMessage = "Please enter a purchase date.")]
        [DataType(DataType.Date)]
        [Display(Name = "Purchase Date")]
        public DateTime? TransactionDate { get; set; }

        public String? Comments { get; set; }

        //--PRESTON--
        //Protected server-issued values are checked again; posted prices are never used to charge money.
        public Dictionary<Int32, String> DisplayedQuotes { get; set; } = new Dictionary<Int32, String>();
        public String? ReviewToken { get; set; }

        //--PRESTON--
        //Display-only data, repopulated by the controller instead of model-bound from the browser.
        [BindNever]
        public String PortfolioName { get; set; } = "";
        [BindNever]
        public String PortfolioNumber { get; set; } = "";
        [BindNever]
        public Decimal PortfolioCashBalance { get; set; }
        [BindNever]
        public List<Stock> Stocks { get; set; } = new List<Stock>();
        [BindNever]
        public Dictionary<Int32, StockQuote> Quotes { get; set; } = new Dictionary<Int32, StockQuote>();

        //--PRESTON--
        //The controller calculates the summary from current database balances and a current quote.
        [BindNever]
        public Boolean OrderReady { get; set; }
        [BindNever]
        public String? SelectedStockName { get; set; }
        [BindNever]
        public String? FundingAccountText { get; set; }
        [BindNever]
        public Decimal? CurrentPrice { get; set; }
        [BindNever]
        public Decimal? ShareCost { get; set; }
        [BindNever]
        public Decimal? TotalCost { get; set; }
        [BindNever]
        public Decimal? FundingBalanceAfter { get; set; }
        [BindNever]
        public Decimal? PortfolioBalanceAfter { get; set; }
    }
}
