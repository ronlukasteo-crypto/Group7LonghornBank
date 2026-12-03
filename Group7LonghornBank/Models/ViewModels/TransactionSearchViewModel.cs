//Name: Lukas Ronningen
//Date: 12/02/2026
//Description: Search criteria and sort choices for one account's transactions (Longhorn Bank, Team 7)

using System.ComponentModel.DataAnnotations;

//View models live in Models/ViewModels but use the Models namespace (HW4 rule)
namespace Group7LonghornBank.Models
{
    //--LUKAS--
    public class TransactionSearchViewModel
    {
        //which account we are searching (carried in a hidden field)
        public Int32 AccountID { get; set; }

        [Display(Name = "Description")]
        public String? SearchDescription { get; set; }

        //null means "All Types"
        [Display(Name = "Transaction Type")]
        public TransactionType? SelectedType { get; set; }

        [Display(Name = "Amount From")]
        [Range(0, 1000000000, ErrorMessage = "Amount must be a positive number.")]
        public Decimal? AmountFrom { get; set; }

        [Display(Name = "Amount To")]
        [Range(0, 1000000000, ErrorMessage = "Amount must be a positive number.")]
        public Decimal? AmountTo { get; set; }

        [Display(Name = "Transaction Number")]
        public Int32? TransactionNumber { get; set; }

        [Display(Name = "Date From")]
        [DataType(DataType.Date)]
        public DateTime? DateFrom { get; set; }

        [Display(Name = "Date To")]
        [DataType(DataType.Date)]
        public DateTime? DateTo { get; set; }

        //Number, Type, Description, Amount, or Date
        [Display(Name = "Sort By")]
        public String SortBy { get; set; } = "Date";

        //Ascending or Descending
        [Display(Name = "Direction")]
        public String SortDirection { get; set; } = "Descending";
    }
}
