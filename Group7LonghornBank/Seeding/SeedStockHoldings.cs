using Microsoft.EntityFrameworkCore;

using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;

namespace Group7LonghornBank.Seeding
{
    public static class SeedStockHoldings
    {
        public static async Task SeedAllStockHoldings(AppDbContext context)
        {
            // No natural key, so skip the whole step if there are rows already
            if (await context.StockHoldings.AnyAsync())
            {
                return;
            }

            // One row per purchase in StockTrans.csv. Each is matched to its Withdraw and Fee
            // transactions (owner, funding account, shares x price = withdrawal amount, ticker in
            // the fee description). The last value is the funding account, used only as a check.
            List<(long StockAccount, String Ticker, int Shares, decimal Price, DateTime Date, int PurchaseTransactionId, int FeeTransactionId, long FundingAccount)> data =
                new List<(long, String, int, decimal, DateTime, int, int, long)>()
            {
                (2290000024L, "AAPL", 10, 145.03m, new DateTime(2026, 4, 1), 13, 14, 2290000021L),
                (2290000024L, "GME", 5, 321.36m, new DateTime(2026, 4, 3), 15, 16, 2290000024L),
                (2290000024L, "FLCEX", 2, 18.10m, new DateTime(2026, 4, 28), 17, 18, 2290000024L),
                (2290000009L, "AAPL", 2, 100.00m, new DateTime(2026, 3, 5), 19, 20, 2290000009L),
                (2290000009L, "GOOG", 2, 80.00m, new DateTime(2026, 3, 6), 21, 22, 2290000009L),
                (2290000009L, "SPY", 1, 300.00m, new DateTime(2026, 3, 7), 23, 24, 2290000009L),
                (2290000009L, "FLCEX", 1, 15.00m, new DateTime(2026, 3, 8), 25, 26, 2290000009L),
                (2290000009L, "AAPL", 1, 150.00m, new DateTime(2026, 3, 8), 27, 28, 2290000009L)
            };

            String errorFlag = "Start";
            try
            {
                foreach (var row in data)
                {
                    errorFlag = row.Shares + " " + row.Ticker + " in account " + row.StockAccount;

                    Account? investment = await context.Accounts.FirstOrDefaultAsync(a => a.AccountNumber == row.StockAccount);
                    Stock? stock = await context.Stocks.FirstOrDefaultAsync(s => s.Ticker == row.Ticker);
                    Transaction? purchase = await context.Transactions.Include(t => t.Account)
                        .FirstOrDefaultAsync(t => t.TransactionID == row.PurchaseTransactionId);
                    Transaction? fee = await context.Transactions
                        .FirstOrDefaultAsync(t => t.TransactionID == row.FeeTransactionId);

                    if (investment == null || stock == null || purchase == null || fee == null)
                    {
                        throw new Exception("A related account, stock or transaction was not found. Seed the earlier steps first.");
                    }

                    // check: the withdrawal must come out of the funding account in the table
                    if (purchase.Account.AccountNumber != row.FundingAccount)
                    {
                        throw new Exception("Transaction " + purchase.TransactionID + " is not from funding account " + row.FundingAccount + ".");
                    }

                    context.StockHoldings.Add(new StockHolding()
                    {
                        AccountID = investment.AccountID,
                        StockID = stock.StockID,
                        PurchaseTransactionID = purchase.TransactionID,
                        FeeTransactionID = fee.TransactionID,
                        SharesPurchased = row.Shares,
                        PurchasePrice = row.Price,
                        PurchaseDate = row.Date
                    });
                }
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                throw new Exception("There was a problem adding the stock holding: " + errorFlag, ex);
            }
        }
    }
}
