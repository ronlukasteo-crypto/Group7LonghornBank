//Name: Lukas Ronningen
//Date: 12/02/2026
//Description: Form fields for the withdraw page (Longhorn Bank, Team 7)

using System.ComponentModel.DataAnnotations;

//View models live in Models/ViewModels but use the Models namespace (HW4 rule)
namespace Group7LonghornBank.Models
{
    //--LUKAS--
    public class WithdrawViewModel
    {
        [Required(ErrorMessage = "Please choose an account.")]
        [Display(Name = "Account")]
        public Int32? AccountID { get; set; }

        //nullable so a blank box gives the Required message instead of silently becoming 0
        [Required(ErrorMessage = "Please enter an amount.")]
        [DataType(DataType.Currency)]
        public Decimal? Amount { get; set; }

        //defaults to today in the GET action (D3); only used for recordkeeping
        [Required(ErrorMessage = "Please enter a date.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date")]
        public DateTime TransactionDate { get; set; }

        //D20: for a plain withdrawal the customer's text goes in Description
        public String? Description { get; set; }

        public String? Comments { get; set; }

        //D6: only used for an unqualified IRA distribution; null (no default) until the customer chooses.
        //The controller makes it required in that one case because the form can't know the account's type up front.
        [Display(Name = "IRA fee option")]
        public FeeOption? FeeOption { get; set; }
    }
}
