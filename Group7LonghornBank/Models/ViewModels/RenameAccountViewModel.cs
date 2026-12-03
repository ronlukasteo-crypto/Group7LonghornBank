//Name: Sadien Hirzallah
//Date: 12/03/2026
//Description: Form fields for renaming one of the customer's accounts (Longhorn Bank, Team 7)

using System.ComponentModel.DataAnnotations;

//View models live in Models/ViewModels but use the Models namespace (HW4 rule)
namespace Group7LonghornBank.Models
{
    //--SADIEN--
    //S6: only the name can change. The account number is never part of the form, so it can't be changed.
    public class RenameAccountViewModel
    {
        //which account (a hidden field; the controller re-checks that it belongs to this customer)
        public Int32 AccountID { get; set; }

        [Required(ErrorMessage = "Please enter an account name.")]
        [StringLength(50, ErrorMessage = "Account name can be at most 50 characters.")]
        [Display(Name = "New Account Name")]
        public String AccountName { get; set; }
    }
}
