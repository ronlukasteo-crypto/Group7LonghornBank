//Name: Lukas Ronningen
//Date: 12/01/2026
//Description: Shared IRA and overdraft rules used by deposits, withdrawals, and transfers (Longhorn Bank, Team 7)

using Microsoft.EntityFrameworkCore;
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;

namespace Group7LonghornBank.Utilities
{
    //--LUKAS--
    //Small static helper class, like the template's helper classes. Every money page calls these
    //methods so the IRA and overdraft rules are written in exactly one place (CLAUDE.md 5.2).
    public static class TransactionRules
    {
        //Spec: the most a customer can contribute to an IRA
        public const Decimal IRA_CONTRIBUTION_LIMIT = 5000m;

        //D4 + Q&A #51: age 70 can still contribute, age 65 is qualified (both inclusive)
        public const Int32 IRA_MAX_CONTRIBUTION_AGE = 70;
        public const Int32 IRA_QUALIFIED_AGE = 65;

        //D6: unqualified distributions have a $3,000 maximum and a $30 fee
        public const Decimal IRA_UNQUALIFIED_MAX = 3000m;
        public const Decimal IRA_UNQUALIFIED_FEE = 30m;
        public const String IRA_FEE_DESCRIPTION = "Fee: Unqualified IRA distribution";

        //D5 + D23: contributions are deposits (including the initial deposit) and transfers INTO this IRA.
        //Approved and Pending both count (Q&A #52), rejected and inactive ones do not.
        //Withdrawals, fees, and transfers out are never counted, so taking money out doesn't free up room.
        public static async Task<Decimal> GetIraContributionsAsync(AppDbContext context, Int32 intAccountID)
        {
            //a transfer INTO the account is a Transfer with a positive amount from this account's point of view
            Decimal decContributions = await context.Transactions
                                            .Where(t => t.AccountID == intAccountID
                                                     && t.IsActive == true
                                                     && t.ApprovalStatus != ApprovalStatus.Rejected
                                                     && (t.TransactionType == TransactionType.Deposit
                                                         || (t.TransactionType == TransactionType.Transfer && t.Amount > 0)))
                                            .SumAsync(t => t.Amount);

            return decContributions;
        }

        //Room left under the $5,000 limit, never below $0
        public static async Task<Decimal> GetRemainingIraContributionAsync(AppDbContext context, Int32 intAccountID)
        {
            Decimal decContributions = await GetIraContributionsAsync(context, intAccountID);
            Decimal decRemaining = IRA_CONTRIBUTION_LIMIT - decContributions;

            if (decRemaining < 0)
            {
                decRemaining = 0;
            }

            return decRemaining;
        }

        //D4: a customer may contribute only if they are 70 or younger.
        //Employees have no birthday, so a missing birthday can't contribute.
        public static Boolean CanContributeToIra(AppUser user)
        {
            if (user.Birthday == null)
            {
                return false;
            }

            Int32 intAge = BankRules.GetAge(user.Birthday.Value);
            return intAge <= IRA_MAX_CONTRIBUTION_AGE;
        }

        //D4: a distribution is qualified (no fee, no cap) at age 65 or older
        public static Boolean IsQualifiedDistribution(AppUser user)
        {
            if (user.Birthday == null)
            {
                return false;
            }

            Int32 intAge = BankRules.GetAge(user.Birthday.Value);
            return intAge >= IRA_QUALIFIED_AGE;
        }

        //D2 + Q&A #9: true if taking decTotalOut (amount plus any fees) would push the balance below $0
        public static Boolean WouldOverdraw(Account account, Decimal decTotalOut)
        {
            return (account.Balance - decTotalOut) < 0;
        }

        //NOTE: SendInsufficientFundsEmailAsync (D2/D15) is added after Heidi's H0 merges IEmailService.
    }
}
