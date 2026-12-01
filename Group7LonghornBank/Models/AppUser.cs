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
