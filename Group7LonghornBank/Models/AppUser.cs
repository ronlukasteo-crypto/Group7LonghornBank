using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Group7LonghornBank.Models
{
    // Id, Email, UserName, PhoneNumber and PasswordHash are inherited from IdentityUser.
    public class AppUser : IdentityUser
    {
        [Required]
        [Display(Name = "First Name")]
        public String FirstName { get; set; } = String.Empty;

        [StringLength(1)]
        [Display(Name = "MI")]
        public String? MiddleInitial { get; set; }

        [Required]
        [Display(Name = "Last Name")]
        public String LastName { get; set; } = String.Empty;

        [Required]
        public String Street { get; set; } = String.Empty;

        [Required]
        public String City { get; set; } = String.Empty;

        [Required]
        public String State { get; set; } = String.Empty;

        // string, not int: zip codes can start with 0 and we never do math on them
        [Required]
        public String Zip { get; set; } = String.Empty;

        // nullable: Employees.csv has no birthday
        [DisplayFormat(DataFormatString = "{0:MM/dd/yyyy}")]
        public DateTime? Birthday { get; set; }

        [Display(Name = "User Type")]
        public UserType UserType { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }

        // Account and Dispute each point at AppUser twice, so every collection
        // needs [InverseProperty] to say which navigation it pairs with.
        [InverseProperty(nameof(Account.User))]
        public List<Account> Accounts { get; set; } = new List<Account>();

        [InverseProperty(nameof(Account.ReviewedBy))]
        public List<Account> AccountsReviewed { get; set; } = new List<Account>();

        [InverseProperty(nameof(Dispute.SubmittedBy))]
        public List<Dispute> DisputesSubmitted { get; set; } = new List<Dispute>();

        [InverseProperty(nameof(Dispute.ResolvedBy))]
        public List<Dispute> DisputesResolved { get; set; } = new List<Dispute>();

        //--SADIEN--
        //D4 + Q&A #51: age 70 can still contribute to an IRA, age 65 is qualified (both inclusive)
        public const Int32 IRA_MAX_CONTRIBUTION_AGE = 70;
        public const Int32 IRA_QUALIFIED_AGE = 65;

        //Whole years old as of today; employees have no birthday, so 0
        public Int32 Age
        {
            get
            {
                if (Birthday == null)
                {
                    return 0;
                }

                DateTime datToday = DateTime.Today;

                //subtract the years, then take one back if the birthday hasn't happened yet this year
                Int32 intAge = datToday.Year - Birthday.Value.Year;
                if (Birthday.Value.Date > datToday.AddYears(-intAge))
                {
                    intAge = intAge - 1;
                }
                return intAge;
            }
        }

        //D4: may contribute to an IRA only at age 70 or younger; no birthday = can't
        public Boolean CanContributeToIra
        {
            get { return Birthday != null && Age <= IRA_MAX_CONTRIBUTION_AGE; }
        }

        //D4: an IRA distribution is qualified (no fee, no cap) at age 65 or older
        public Boolean IsQualifiedForIraDistribution
        {
            get { return Birthday != null && Age >= IRA_QUALIFIED_AGE; }
        }

        // Calculated (not stored): first name, middle initial if any, last name
        [Display(Name = "Name")]
        public String FullName
        {
            get
            {
                if (String.IsNullOrWhiteSpace(MiddleInitial))
                {
                    return FirstName + " " + LastName;
                }
                return FirstName + " " + MiddleInitial + " " + LastName;
            }
        }
    }
}
