//Name: Lukas Ronningen
//Date: 12/02/2026
//Description: Everything the account detail page needs: the account, the transactions to show, and pending deposits (Longhorn Bank, Team 7)

//View models live in Models/ViewModels but use the Models namespace (HW4 rule)
namespace Group7LonghornBank.Models
{
    //--LUKAS--
    public class AccountDetailViewModel
    {
        //the account being viewed (its User is included so employees can see the owner)
        public Account Account { get; set; } = null!;

        //the transactions to list: all active ones on the detail page, or the filtered ones after a search
        public List<Transaction> Transactions { get; set; } = new List<Transaction>();

        public TransactionSearchViewModel Search { get; set; } = new TransactionSearchViewModel();

        //deposits waiting for admin approval (D1); they are not in the available balance yet
        public List<Transaction> PendingDeposits { get; set; } = new List<Transaction>();

        //Deposit / Withdraw / Transfer buttons show only for the owner when the account and profile are active (D11, D12)
        public Boolean ShowActionButtons { get; set; }

        //customers see XXXXXX0003; employees and admins see the full number (D17)
        public Boolean ShowFullAccountNumber { get; set; }

        //calculated: total of the pending deposits
        public Decimal PendingTotal
        {
            get { return PendingDeposits.Sum(t => t.Amount); }
        }
    }
}
