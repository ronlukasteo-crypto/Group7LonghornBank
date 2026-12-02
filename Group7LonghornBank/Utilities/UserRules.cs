//Name: Lukas Ronningen
//Date: 12/02/2026
//Description: Rules that look only at an AppUser (age, IRA eligibility, profile status) (Longhorn Bank, Team 7)

using Group7LonghornBank.Models;

namespace Group7LonghornBank.Utilities
{
    //--SADIEN--
    //The only helper class left in Utilities (CLAUDE.md 4.2). Rules about an Account or Transaction
    //are calculated properties on those models; rules that query the database are private controller methods.
    public static class UserRules
    {
        //D4 + Q&A #51: age 70 can still contribute, age 65 is qualified (both inclusive)
        public const Int32 IRA_MAX_CONTRIBUTION_AGE = 70;
        public const Int32 IRA_QUALIFIED_AGE = 65;

        //Whole years old as of today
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

        //D12: false means an employee disabled this customer's profile (view-only mode)
        public static Boolean IsProfileActive(AppUser user)
        {
            return user.IsActive;
        }

        //D4: a customer may contribute to an IRA only if they are 70 or younger.
        //Employees have no birthday, so a missing birthday can't contribute.
        public static Boolean CanContributeToIra(AppUser user)
        {
            if (user.Birthday == null)
            {
                return false;
            }

            return GetAge(user.Birthday.Value) <= IRA_MAX_CONTRIBUTION_AGE;
        }

        //D4: a distribution is qualified (no fee, no cap) at age 65 or older
        public static Boolean IsQualifiedDistribution(AppUser user)
        {
            if (user.Birthday == null)
            {
                return false;
            }

            return GetAge(user.Birthday.Value) >= IRA_QUALIFIED_AGE;
        }
    }
}
