//Name: Preston Tu
//Date: 12/02/2026
//Description: Shared investment-account rules: balanced portfolio, stock value, total fees (Longhorn Bank, Team 7)

using Microsoft.EntityFrameworkCore;
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;
using Group7LonghornBank.Services;

namespace Group7LonghornBank.Utilities
{
    //--PRESTON--
    public static class PortfolioRules
    {
        //D7: $10 per stock purchase, $15 per sale (per transaction, not per share)
        public const Decimal PURCHASE_FEE = 10m;
        public const Decimal SALE_FEE = 15m;

        //D9: bonus is 10% of (stock value + cash)
        public const Decimal BONUS_RATE = 0.10m;

        //loads one investment account with its lots, stocks, types, sales, and fee transactions
        //so the methods below work (they only see data that was Included)
        public static async Task<Account?> LoadPortfolioAsync(AppDbContext context, Int32 intAccountID)
        {
            Account? portfolio = await context.Accounts
                                    .Include(a => a.User)
                                    .Include(a => a.Transactions)
                                    .Include(a => a.StockHoldings).ThenInclude(h => h.Stock).ThenInclude(s => s.StockType)
                                    .Include(a => a.StockHoldings).ThenInclude(h => h.StockSales)
                                    .Include(a => a.StockHoldings).ThenInclude(h => h.PurchaseTransaction)
                                    .Include(a => a.StockHoldings).ThenInclude(h => h.FeeTransaction)
                                    .FirstOrDefaultAsync(a => a.AccountID == intAccountID);

            //FIFO order everywhere: purchase date, then holding id
            if (portfolio != null)
            {
                portfolio.StockHoldings = portfolio.StockHoldings
                                            .OrderBy(h => h.PurchaseDate)
                                            .ThenBy(h => h.StockHoldingID)
                                            .ToList();
            }

            return portfolio;
        }

        //shares bought minus the sum of shares sold from this lot
        public static Int32 GetRemainingShares(StockHolding holding)
        {
            return holding.SharesPurchased - holding.StockSales.Sum(s => s.SharesSold);
        }

        //D9: >= 2 different Ordinary stocks, >= 1 Index Fund, >= 1 Mutual Fund (lots with shares left only)
        public static Boolean IsBalanced(Account portfolio)
        {
            List<StockHolding> activeLots = portfolio.StockHoldings.Where(h => GetRemainingShares(h) > 0).ToList();

            Int32 intOrdinary = activeLots.Where(h => h.Stock.StockType.TypeName == "Ordinary")
                                          .Select(h => h.StockID).Distinct().Count();
            Boolean bolIndex = activeLots.Any(h => h.Stock.StockType.TypeName == "Index Fund");
            Boolean bolMutual = activeLots.Any(h => h.Stock.StockType.TypeName == "Mutual Fund");

            return intOrdinary >= 2 && bolIndex && bolMutual;
        }

        //D8: value of all remaining shares at current prices; null if ANY needed price is unavailable
        public static Decimal? GetStockValue(Account portfolio, Dictionary<String, StockQuote> quotes)
        {
            Decimal decTotal = 0m;

            foreach (StockHolding holding in portfolio.StockHoldings)
            {
                Int32 intRemaining = GetRemainingShares(holding);

                //lots that are completely sold don't need a price
                if (intRemaining <= 0)
                {
                    continue;
                }

                //missing quote (null or absent) means the total can't be trusted; never substitute $0
                if (quotes == null || quotes.ContainsKey(holding.Stock.Ticker) == false || quotes[holding.Stock.Ticker] == null)
                {
                    return null;
                }

                decTotal += intRemaining * quotes[holding.Stock.Ticker].Price;
            }

            return decTotal;
        }

        //OD1: every active Fee transaction on this account PLUS purchase fees linked by its lots that sit on
        //another account, each fee counted once (by TransactionID)
        public static Decimal GetTotalFees(Account portfolio)
        {
            Dictionary<Int32, Decimal> fees = new Dictionary<Int32, Decimal>();

            //fees posted to this account
            foreach (Transaction transaction in portfolio.Transactions.Where(t => t.TransactionType == TransactionType.Fee && t.IsActive))
            {
                fees[transaction.TransactionID] = Math.Abs(transaction.Amount);
            }

            //purchase fees that were paid from another account
            foreach (StockHolding holding in portfolio.StockHoldings)
            {
                if (holding.FeeTransaction != null && holding.FeeTransaction.IsActive)
                {
                    fees[holding.FeeTransaction.TransactionID] = Math.Abs(holding.FeeTransaction.Amount);
                }
            }

            return fees.Values.Sum();
        }
    }
}
