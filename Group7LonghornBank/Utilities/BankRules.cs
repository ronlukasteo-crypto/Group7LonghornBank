//Name: Sadien Hirzallah
//Date: 12/01/2026
//Description: Shared banking helper methods that every controller calls (Longhorn Bank, Team 7)

using Microsoft.EntityFrameworkCore;
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;

namespace Group7LonghornBank.Utilities
{
    //--SADIEN--
    //Small static helper class, like the template's helper classes. Everyone calls these methods
    //instead of re-writing the rule, so the whole team follows the same rules (CLAUDE.md 5.2).
    public static class BankRules
    {
        //Spec + Q&A #3, #4: deposits of $5,000 or more need admin approval
        public const Decimal LARGE_DEPOSIT_LIMIT = 5000m;

        //Spec: the first account number is 2290000001
        public const Int64 FIRST_ACCOUNT_NUMBER = 2290000001;

        //D17: customer pages show only the last 4 digits, for example "XXXXXX0003"
        public static String MaskAccountNumber(Int64 lngAccountNumber)
        {
            String strNumber = lngAccountNumber.ToString();

            //account numbers are 10 digits, but pad just in case so Substring never fails
            if (strNumber.Length < 4)
            {
                strNumber = strNumber.PadLeft(4, '0');
            }

            String strLastFour = strNumber.Substring(strNumber.Length - 4);
            return "XXXXXX" + strLastFour;
        }

        //Whole years old as of today (D4: IRA rules use this)
        public static Int32 GetAge(DateTime datBirthday)
        {
            DateTime datToday = DateTime.Today;

            //subtract the years, then take one back if the birthday hasn't happened yet this year
            Int32 intAge = datToday.Year - datBirthday.Year;
            if (datBirthday.Date > datToday.AddYears(-intAge))
            {
                intAge = intAge - 1;
            }

            return intAge;
        }

        //Seed amounts have mixed signs (CLAUDE.md 3.1), so never decide direction from the sign alone.
        //Withdraw and Fee always take money out. Transfer takes money out only when its Amount is negative.
        //Deposit (and the Bonus type, once it exists) never take money out, so they fall into the else.
        public static Boolean IsMoneyOut(Transaction transaction)
        {
            Boolean bolMoneyOut;

            if (transaction.TransactionType == TransactionType.Withdraw || transaction.TransactionType == TransactionType.Fee)
            {
                bolMoneyOut = true;
            }
            else if (transaction.TransactionType == TransactionType.Transfer)
            {
                bolMoneyOut = transaction.Amount < 0;
            }
            else
            {
                bolMoneyOut = false;
            }

            return bolMoneyOut;
        }

        //Amount from the account's point of view: negative = money leaves, positive = money arrives (D24)
        public static Decimal GetSignedAmount(Transaction transaction)
        {
            Decimal decAbsolute = Math.Abs(transaction.Amount);

            if (IsMoneyOut(transaction))
            {
                return -decAbsolute;
            }

            return decAbsolute;
        }

        //Spec: account numbers go up by one from the highest existing number
        public static async Task<Int64> GetNextAccountNumberAsync(AppDbContext context)
        {
            //no accounts yet, so start at the first number
            if (await context.Accounts.AnyAsync() == false)
            {
                return FIRST_ACCOUNT_NUMBER;
            }

            Int64 lngHighest = await context.Accounts.MaxAsync(a => a.AccountNumber);
            return lngHighest + 1;
        }

        //Spec: a customer with no banking product must apply for one before doing anything else.
        //Counts accounts in every status, so a pending investment application also counts.
        public static async Task<Boolean> HasAnyAccountAsync(AppDbContext context, String strUserName)
        {
            return await context.Accounts.AnyAsync(a => a.User.UserName == strUserName);
        }

        //D12: false means an employee disabled this customer's profile (view-only mode)
        public static Boolean IsProfileActive(AppUser user)
        {
            return user.IsActive;
        }

        //D10 + D11: money may move only if the account is active and, for an investment (Stock)
        //account, only after an admin approved it
        public static Boolean CanUseAccount(Account account)
        {
            if (account.IsActive == false)
            {
                return false;
            }

            if (account.AccountType == AccountType.Stock && account.ApprovalStatus != ApprovalStatus.Approved)
            {
                return false;
            }

            return true;
        }

        //D25: default names, which customers can rename later
        public static String GetDefaultAccountName(AccountType type)
        {
            String strName = "";

            switch (type)
            {
                case AccountType.Checking:
                    strName = "Longhorn Checking";
                    break;
                case AccountType.Savings:
                    strName = "Longhorn Savings";
                    break;
                case AccountType.IRA:
                    strName = "Longhorn IRA";
                    break;
                case AccountType.Stock:
                    strName = "Longhorn Investment";
                    break;
            }

            return strName;
        }
    }
}
