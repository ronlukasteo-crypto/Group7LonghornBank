using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;

namespace Group7LonghornBank.Seeding
{
    public static class SeedDisputes
    {
        public static async Task SeedAllDisputes(UserManager<AppUser> userManager, AppDbContext context)
        {
            // No natural key, so skip the whole step if there are rows already
            if (await context.Disputes.AnyAsync())
            {
                return;
            }

            // (TransactionID, customer email, CorrectAmount, CustomerComment, Status) from Disputes.csv.
            // The sheet doesn't say who resolved them, so ResolvedByUserID, DeleteRequested and
            // AdminComment stay null/false/null (Decision D11). Comments are copied exactly.
            List<(int TransactionId, String CustomerEmail, decimal CorrectAmount, String Comment, DisputeStatus Status)> data =
                new List<(int, String, decimal, String, DisputeStatus)>()
            {
                (10, "cbaker@freezing.co.uk", 300.00m, "I don\u2019t remember buying so many snacks", DisputeStatus.Submitted),
                (7, "cbaker@freezing.co.uk", 2000.00m, "I deposited more than $1,600", DisputeStatus.Adjusted),
                (14, "cbaker@freezing.co.uk", 0.00m, "Remove my fee!", DisputeStatus.Rejected)
            };

            String errorFlag = "Start";
            try
            {
                foreach (var row in data)
                {
                    errorFlag = "dispute on transaction " + row.TransactionId;

                    AppUser? customer = await userManager.FindByEmailAsync(row.CustomerEmail);
                    if (customer == null)
                    {
                        throw new Exception("No user with email " + row.CustomerEmail + ". Seed the users first.");
                    }

                    Transaction? transaction = await context.Transactions.FirstOrDefaultAsync(t => t.TransactionID == row.TransactionId);
                    if (transaction == null)
                    {
                        throw new Exception("Transaction " + row.TransactionId + " not found. Seed the transactions first.");
                    }

                    context.Disputes.Add(new Dispute()
                    {
                        TransactionID = transaction.TransactionID,
                        SubmittedByUserID = customer.Id,
                        ResolvedByUserID = null,
                        CustomerComment = row.Comment,
                        CorrectAmount = row.CorrectAmount,
                        DeleteRequested = false,
                        DisputeStatus = row.Status,
                        AdminComment = null
                    });
                }
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                throw new Exception("There was a problem adding the " + errorFlag, ex);
            }
        }
    }
}
