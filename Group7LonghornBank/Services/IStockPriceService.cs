//Name: Preston Tu
//Date: 12/02/2026
//Description: Interface for the live stock price service (Longhorn Bank, Team 7)

namespace Group7LonghornBank.Services
{
    //--PRESTON--
    public interface IStockPriceService
    {
        //D8: returns null if the price can't be retrieved for any reason
        Task<StockQuote?> GetQuoteAsync(String strTicker);
    }
}
