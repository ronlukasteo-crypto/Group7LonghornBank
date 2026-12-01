using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;

namespace Group7LonghornBank.Seeding
{
    public static class SeedAccounts
    {
        public static async Task SeedAllAccounts(UserManager<AppUser> userManager, AppDbContext context)
        {
            // (AccountNumber, owner email, AccountName, AccountType, Balance, ApprovalStatus, reviewer email)
            // from Accounts.csv.
            // Reviewer "Jason White" is the user j.white@longhornbank.neet.
            List<(long Number, String OwnerEmail, String Name, AccountType Type, decimal Balance, ApprovalStatus? Approval, String? ReviewerEmail)> data =
                new List<(long, String, String, AccountType, decimal, ApprovalStatus?, String?)>()
            {
                (2290000001L, "Dixon@aool.com", "Shan's Stock", AccountType.Stock, 0.00m, ApprovalStatus.Approved, "j.white@longhornbank.neet"),
                (2290000002L, "willsheff@email.com", "William's Savings", AccountType.Savings, 40035.50m, null, null),
                (2290000003L, "smartinmartin.Martin@aool.com", "Gregory's Checking", AccountType.Checking, 39779.49m, null, null),
                (2290000004L, "avelasco@yaho.com", "Allen's Checking", AccountType.Checking, 47277.33m, null, null),
                (2290000005L, "rwood@voyager.net", "Reagan's Checking", AccountType.Checking, 70812.15m, null, null),
                (2290000006L, "nelson.Kelly@aool.com", "Kelly's Savings", AccountType.Savings, 21901.97m, null, null),
                (2290000007L, "erynrice@aool.com", "Eryn's Checking", AccountType.Checking, 70480.99m, null, null),
                (2290000008L, "westj@pioneer.net", "Jake's Savings", AccountType.Savings, 7916.40m, null, null),
                (2290000009L, "mb@aool.com", "Michelle's Stock", AccountType.Stock, 0.00m, ApprovalStatus.Approved, "j.white@longhornbank.neet"),
                (2290000010L, "jeff@ggmail.com", "Jeffrey's Savings", AccountType.Savings, 69576.83m, null, null),
                (2290000011L, "nelson.Kelly@aool.com", "Kelly's Stock", AccountType.Stock, 0.00m, ApprovalStatus.Approved, "j.white@longhornbank.neet"),
                (2290000012L, "erynrice@aool.com", "Eryn's Checking 2", AccountType.Checking, 30279.33m, null, null),
                (2290000013L, "mackcloud@pimpdaddy.com", "Jennifer's IRA", AccountType.IRA, 53177.21m, null, null),
                (2290000014L, "ss34@ggmail.com", "Sarah's Savings", AccountType.Savings, 11958.08m, null, null),
                (2290000015L, "tanner@ggmail.com", "Jeremy's Savings", AccountType.Savings, 72990.47m, null, null),
                (2290000016L, "liz@ggmail.com", "Elizabeth's Savings", AccountType.Savings, 7417.20m, null, null),
                (2290000017L, "ra@aoo.com", "Allen's IRA", AccountType.IRA, 75866.69m, null, null),
                (2290000018L, "johnsmith187@aool.com", "John's Stock", AccountType.Stock, 0.00m, ApprovalStatus.Approved, "j.white@longhornbank.neet"),
                (2290000019L, "mclarence@aool.com", "Clarence's Savings", AccountType.Savings, 1642.82m, null, null),
                (2290000020L, "ss34@ggmail.com", "Sarah's Checking", AccountType.Checking, 84421.45m, null, null),
                (2290000021L, "cbaker@freezing.co.uk", "CBaker's Checking", AccountType.Checking, 4523.00m, null, null),
                (2290000022L, "cbaker@freezing.co.uk", "CBaker's Savings", AccountType.Savings, 1000.00m, null, null),
                (2290000023L, "cbaker@freezing.co.uk", "CBaker's IRA", AccountType.IRA, 1000.00m, null, null),
                (2290000024L, "cbaker@freezing.co.uk", "CBaker's Stock", AccountType.Stock, 1.00m, ApprovalStatus.Approved, "j.white@longhornbank.neet"),
                (2290000025L, "chaley@thug.com", "C-dawg's Checking", AccountType.Checking, 4.04m, null, null),
                (2290000026L, "chaley@thug.com", "C-dawg's Savings", AccountType.Savings, 350.00m, null, null),
                (2290000027L, "mgar@aool.com", "Margaret's IRA", AccountType.IRA, 3500.00m, null, null),
                (2290000028L, "ra@aoo.com", "Allen's Checking", AccountType.Checking, 1000.00m, null, null)
            };

            String errorFlag = "Start";
            try
            {
                foreach (var row in data)
                {
                    errorFlag = row.Number.ToString();

                    // skip if this account number is already in the database
                    if (await context.Accounts.AnyAsync(a => a.AccountNumber == row.Number))
                    {
                        continue;
                    }

                    // FindByEmailAsync ignores capitalization (the sheets mix it)
                    AppUser? owner = await userManager.FindByEmailAsync(row.OwnerEmail);
                    if (owner == null)
                    {
                        throw new Exception("No user with email " + row.OwnerEmail + ". Seed the users first.");
                    }

                    String? reviewerId = null;
                    if (row.ReviewerEmail != null)
                    {
                        AppUser? reviewer = await userManager.FindByEmailAsync(row.ReviewerEmail);
                        if (reviewer == null)
                        {
                            throw new Exception("No reviewer with email " + row.ReviewerEmail + ".");
                        }
                        reviewerId = reviewer.Id;
                    }

                    context.Accounts.Add(new Account()
                    {
                        AccountNumber = row.Number,
                        AccountName = row.Name,
                        AccountType = row.Type,
                        Balance = row.Balance,
                        ApprovalStatus = row.Approval,
                        IsActive = true,
                        UserID = owner.Id,
                        ReviewedByUserID = reviewerId
                    });
                }
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                throw new Exception("There was a problem adding the account: " + errorFlag, ex);
            }
        }
    }
}
