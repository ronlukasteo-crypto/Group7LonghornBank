//Name: Preston Tu
//Date: 12/02/2026
//Description: Data displayed on the portfolio detail page (Longhorn Bank, Team 7)

//--PRESTON--
using Group7LonghornBank.Services;

namespace Group7LonghornBank.Models
{
    //--PRESTON--
    //A view model is page data only; it has no DbSet, table, or migration.
    public class PortfolioDetailViewModel
    {
        public Account Portfolio { get; set; } = null!;

        //--PRESTON--
        //P1: lots stay separate; only quotes successfully returned by P0 are stored here.
        public List<StockHolding> Holdings { get; set; } = new List<StockHolding>();
        public Dictionary<String, StockQuote> Quotes { get; set; } = new Dictionary<String, StockQuote>();

        //D8: null means Unavailable, while an empty portfolio legitimately has $0 in stock.
        public Decimal? StockValue { get; set; }
        public Decimal? TotalValue { get; set; }
        public List<Transaction> RecentCashTransactions { get; set; } = new List<Transaction>();
        public List<IGrouping<int, StockSale>> SaleHistory { get; set; } = new List<IGrouping<int, StockSale>>();
        public bool HasMoreSales { get; set; }
        public Boolean CanTrade { get; set; }
    }
}
