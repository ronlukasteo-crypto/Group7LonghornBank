//Name: Preston Tu
//Date: 12/02/2026
//Description: One stock price quote returned by the price service (Longhorn Bank, Team 7)

namespace Group7LonghornBank.Services
{
    //--PRESTON--
    //Plain class holding what the price service found; not a database table
    public class StockQuote
    {
        public String Ticker { get; set; } = "";
        public Decimal Price { get; set; }
        public DateTime RetrievedAt { get; set; }

        //shown to users next to the price, e.g. "Finnhub"
        public String Source { get; set; } = "";
    }
}
