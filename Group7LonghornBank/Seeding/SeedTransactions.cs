using Microsoft.EntityFrameworkCore;

using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;

namespace Group7LonghornBank.Seeding
{
    public static class SeedTransactions
    {
        public static async Task SeedAllTransactions(AppDbContext context)
        {
            // Transactions have no natural key, so skip the whole step if there are rows already
            if (await context.Transactions.AnyAsync())
            {
                return;
            }

            // (ID, Type, Description, account number, Amount, Date, Comments) from Transactions.csv.
            // Amounts are stored by magnitude (sign in the sheet is ignored). Rows 27 and 28 use 2026-03-08.
            // The owner is not stored: it comes from Account.User.
            List<(int Id, TransactionType Type, String? Description, long AccountNumber, decimal Amount, DateTime? Date, String? Comments)> data =
                new List<(int, TransactionType, String?, long, decimal, DateTime?, String?)>()
            {
                (1, TransactionType.Deposit, null, 2290000021L, 4000.00m, new DateTime(2026, 1, 15), null),
                (2, TransactionType.Deposit, null, 2290000022L, 2200.00m, new DateTime(2026, 3, 5), "paycheck"),
                (3, TransactionType.Deposit, null, 2290000022L, 6000.00m, new DateTime(2026, 3, 9), null),
                (4, TransactionType.Transfer, "Transfer to 2290000021", 2290000022L, 1200.00m, new DateTime(2026, 4, 14), "adding to checking"),
                (5, TransactionType.Transfer, "Transfer from 2290000022", 2290000021L, 1200.00m, new DateTime(2026, 4, 14), null),
                (6, TransactionType.Withdraw, null, 2290000022L, 352.00m, new DateTime(2026, 4, 21), "to have cash"),
                (7, TransactionType.Deposit, null, 2290000023L, 1500.00m, new DateTime(2026, 3, 8), null),
                (8, TransactionType.Transfer, "Transfer to 2290000021", 2290000024L, 3000.00m, new DateTime(2026, 4, 20), null),
                (9, TransactionType.Transfer, "Transfer from 2290000024", 2290000021L, 3000.00m, new DateTime(2026, 4, 20), null),
                (10, TransactionType.Withdraw, null, 2290000021L, 578.12m, new DateTime(2026, 4, 19), "WebAI project snack expenses"),
                (11, TransactionType.Transfer, "Transfer to 2290000025", 2290000026L, 52.00m, new DateTime(2026, 4, 29), null),
                (12, TransactionType.Transfer, "Transfer from 2290000026", 2290000025L, 52.00m, new DateTime(2026, 4, 29), null),
                (13, TransactionType.Withdraw, "Stock Purchase - Account 2290000024", 2290000021L, 1450.30m, new DateTime(2026, 4, 1), null),
                (14, TransactionType.Fee, "Fee: AAPL", 2290000024L, 10.00m, new DateTime(2026, 4, 1), null),
                (15, TransactionType.Withdraw, "Stock Purchase - Account 2290000024", 2290000024L, 1606.80m, new DateTime(2026, 4, 3), "YOLO"),
                (16, TransactionType.Fee, "Fee: GME", 2290000024L, 10.00m, new DateTime(2026, 4, 3), null),
                (17, TransactionType.Withdraw, "Stock Purchase - Account 2290000024", 2290000024L, 36.20m, new DateTime(2026, 4, 28), null),
                (18, TransactionType.Fee, "Fee: FLCEX", 2290000024L, 10.00m, new DateTime(2026, 4, 28), null),
                (19, TransactionType.Withdraw, "Stock Purchase - Account 2290000009", 2290000009L, 200.00m, new DateTime(2026, 3, 5), null),
                (20, TransactionType.Fee, "Fee: AAPL", 2290000009L, 10.00m, new DateTime(2026, 3, 5), null),
                (21, TransactionType.Withdraw, "Stock Purchase - Account 2290000009", 2290000009L, 160.00m, new DateTime(2026, 3, 6), null),
                (22, TransactionType.Fee, "Fee: GOOG", 2290000009L, 10.00m, new DateTime(2026, 3, 6), null),
                (23, TransactionType.Withdraw, "Stock Purchase - Account 2290000009", 2290000009L, 300.00m, new DateTime(2026, 3, 7), "I am investing for my future"),
                (24, TransactionType.Fee, "Fee: SPY", 2290000009L, 10.00m, new DateTime(2026, 3, 7), null),
                (25, TransactionType.Withdraw, "Stock Purchase - Account 2290000009", 2290000009L, 15.00m, new DateTime(2026, 3, 8), null),
                (26, TransactionType.Fee, "Fee: FLCEX", 2290000009L, 10.00m, new DateTime(2026, 3, 8), null),
                (27, TransactionType.Withdraw, "Stock Purchase - Account 2290000009", 2290000009L, 150.00m, new DateTime(2026, 3, 8), null),
                (28, TransactionType.Fee, "Fee: AAPL", 2290000009L, 10.00m, new DateTime(2026, 3, 8), null)
            };

            // AccountNumber -> AccountID
            Dictionary<long, int> accountIds = await context.Accounts.ToDictionaryAsync(a => a.AccountNumber, a => a.AccountID);

            String errorFlag = "Start";
            try
            {
                // SQL Server hands out TransactionIDs itself, so add the rows in ID order and save
                // after EACH row. Then the IDs come out as 1, 2, 3 ... and match the spreadsheet.
                foreach (var row in data)
                {
                    errorFlag = "transaction " + row.Id;

                    if (accountIds.TryGetValue(row.AccountNumber, out int accountId) == false)
                    {
                        throw new Exception("Account " + row.AccountNumber + " not found. Seed the accounts first.");
                    }

                    Transaction t = new Transaction()
                    {
                        AccountID = accountId,
                        TransactionType = row.Type,
                        Description = row.Description,
                        Amount = row.Amount,
                        TransactionDate = row.Date,
                        Comments = row.Comments,
                        ApprovalStatus = ApprovalStatus.Approved, // D8
                        IsActive = true
                    };
                    context.Transactions.Add(t);
                    await context.SaveChangesAsync();

                    // check that SQL Server gave us the number we expected
                    if (t.TransactionID != row.Id)
                    {
                        throw new Exception("Transaction ID mismatch: spreadsheet ID " + row.Id +
                            " was saved as " + t.TransactionID + ". The database needs to be dropped and " +
                            "recreated (ask before doing that), then run the seeding again.");
                    }
                }

                // Link the two halves of each transfer, in both directions (Decision D9)
                int[,] pairs = { { 4, 5 }, { 8, 9 }, { 11, 12 } };
                for (int i = 0; i < pairs.GetLength(0); i++)
                {
                    errorFlag = "transfer pair " + pairs[i, 0] + " and " + pairs[i, 1];
                    Transaction first = await context.Transactions.SingleAsync(t => t.TransactionID == pairs[i, 0]);
                    Transaction second = await context.Transactions.SingleAsync(t => t.TransactionID == pairs[i, 1]);
                    first.LinkedTransactionID = second.TransactionID;
                    second.LinkedTransactionID = first.TransactionID;
                }
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                throw new Exception("There was a problem adding " + errorFlag, ex);
            }
        }
    }
}
