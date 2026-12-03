//Name: Sadien Hirzallah
//Date: 12/03/2026
//Description: Form fields for applying for a new account (Longhorn Bank, Team 7)

using System.ComponentModel.DataAnnotations;

//View models live in Models/ViewModels but use the Models namespace (HW4 rule)
namespace Group7LonghornBank.Models
{
    //--SADIEN--
    //S4: the spec requires only two fields: the account type and the initial deposit
    public class ApplyViewModel
    {
        //nullable so "Select an account type" (blank) fails [Required] instead of defaulting to Checking
        [Required(ErrorMessage = "Please choose an account type.")]
        [Display(Name = "Account Type")]
        public AccountType? SelectedType { get; set; }

        //D26: required and > $0 for checking, savings, and IRA; optional (>= $0) for investment.
        //That depends on the type, so the controller checks it; here we only stop negative numbers.
        [Display(Name = "Initial Deposit")]
        [DataType(DataType.Currency)]
        [Range(0, 1000000000, ErrorMessage = "Initial deposit can't be negative.")]
        public Decimal? InitialDeposit { get; set; }
    }
}
