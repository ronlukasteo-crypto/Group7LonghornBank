//Name: Lukas Ronningen
//Date: 12/02/2026
//Description: Form fields for the transfer page and the values shown on its confirmation page (Longhorn Bank, Team 7)

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

//View models live in Models/ViewModels but use the Models namespace (HW4 rule)
namespace Group7LonghornBank.Models
{
    //--LUKAS--
    public class TransferViewModel
    {
        [Required(ErrorMessage = "Please choose the account to transfer from.")]
        [Display(Name = "From Account")]
        public Int32? FromAccountID { get; set; }

        [Required(ErrorMessage = "Please choose the account to transfer to.")]
        [Display(Name = "To Account")]
        public Int32? ToAccountID { get; set; }

        //nullable so a blank box gives the Required message instead of silently becoming 0
        [Required(ErrorMessage = "Please enter an amount.")]
        [DataType(DataType.Currency)]
        public Decimal? Amount { get; set; }

        //defaults to today in the GET action (D3); only used for recordkeeping
        [Required(ErrorMessage = "Please enter a date.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date")]
        public DateTime TransactionDate { get; set; }

        //D20: customer-typed text on a transfer goes in Comments (the system writes Description)
        public String? Comments { get; set; }

        //D6: only used when transferring OUT of an IRA before age 65; null (no default) until the customer chooses
        [Display(Name = "IRA fee option")]
        public FeeOption? FeeOption { get; set; }

        [BindNever]
        public IReadOnlyList<int> UnqualifiedIraSourceIds { get; set; } = [];

        public String? ReviewToken { get; set; }

        //----- everything below is calculated by the controller for the confirmation page; never posted -----
        //[BindNever] keeps these out of model binding and validation, because the browser never sends them

        //what the To account receives (the amount, or amount minus the $30 fee when the fee is included)
        [BindNever]
        public Decimal Received { get; set; }

        //the $30 unqualified IRA fee, or 0
        [BindNever]
        public Decimal Fee { get; set; }

        //what leaves the From account (received amount plus any fee)
        [BindNever]
        public Decimal TotalOut { get; set; }

        [BindNever]
        public Decimal FromBalanceAfter { get; set; }

        [BindNever]
        public Decimal ToBalanceAfter { get; set; }

        [BindNever]
        public String? FromText { get; set; }

        [BindNever]
        public String? ToText { get; set; }

        //set when a transfer into an IRA would pass the $5,000 limit (D5); IraRemaining is the room left
        [BindNever]
        public Boolean OverIraLimit { get; set; }

        [BindNever]
        public Decimal IraRemaining { get; set; }

        //set when the From account can't cover the total out (D2)
        [BindNever]
        public Boolean Overdrawn { get; set; }
    }
}
