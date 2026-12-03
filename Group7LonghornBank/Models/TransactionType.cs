namespace Group7LonghornBank.Models
{
    //Bonus goes last (value 4) so the seeded values stay the same: Deposit 0, Withdraw 1, Transfer 2, Fee 3.
    //It is the balanced portfolio bonus an admin adds to an investment account (spec, OD3)
    public enum TransactionType { Deposit, Withdraw, Transfer, Fee, Bonus }
}
