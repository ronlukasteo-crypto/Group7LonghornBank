using Microsoft.EntityFrameworkCore;

using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;

namespace Group7LonghornBank.Seeding
{
    public static class SeedStocks
    {
        public static async Task SeedAllStocks(AppDbContext context)
        {
            // (Ticker, StockType name, Name) from Stocks.csv
            List<(String Ticker, String TypeName, String Name)> data = new List<(String, String, String)>()
            {
                ("GOOG", "Ordinary", "Alphabet Inc."),
                ("AAPL", "Ordinary", "Apple Inc."),
                ("AMZN", "Ordinary", "Amazon.com Inc."),
                ("LUV", "Ordinary", "Southwest Airlines"),
                ("TXN", "Ordinary", "Texas Instruments"),
                ("HSY", "Ordinary", "The Hershey Company"),
                ("V", "Ordinary", "Visa Inc."),
                ("NKE", "Ordinary", "Nike"),
                ("VWO", "ETF", "Vanguard Emerging Markets ETF"),
                ("CORN", "Futures", "Corn"),
                ("FXAIX", "Mutual Fund", "Fidelity 500 Index Fund"),
                ("F", "Ordinary", "Ford Motor Company"),
                ("BAC", "Ordinary", "Bank of America Corporation"),
                ("VNQ", "ETF", "Vanguard REIT ETF"),
                ("NSDQ", "Index Fund", "Nasdaq Index Fund"),
                ("KMX", "Ordinary", "CarMax, Inc."),
                ("DIA", "Index Fund", "Dow Jones Industrial Average Index Fund"),
                ("SPY", "Index Fund", "S&P 500 Index Fund"),
                ("BEN", "Ordinary", "Franklin Resources, Inc."),
                ("FLCEX", "Mutual Fund", "Fidelity Large Cap Core Enhanced Index Fund"),
                ("GME", "Ordinary", "Gamestop Corp.")
            };

            String errorFlag = "Start";
            try
            {
                foreach (var row in data)
                {
                    errorFlag = row.Ticker;

                    // skip if this ticker is already in the database
                    if (await context.Stocks.AnyAsync(s => s.Ticker == row.Ticker))
                    {
                        continue;
                    }

                    StockType? stockType = await context.StockTypes.FirstOrDefaultAsync(st => st.TypeName == row.TypeName);
                    if (stockType == null)
                    {
                        throw new Exception("Stock type '" + row.TypeName + "' not found. Seed the stock types first.");
                    }

                    context.Stocks.Add(new Stock()
                    {
                        Ticker = row.Ticker,
                        StockName = row.Name,
                        StockTypeID = stockType.StockTypeID
                    });
                }
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                throw new Exception("There was a problem adding the stock: " + errorFlag, ex);
            }
        }
    }
}
