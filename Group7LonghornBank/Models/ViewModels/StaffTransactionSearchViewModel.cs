namespace Group7LonghornBank.Models
{
    public record StaffTransactionSearchViewModel(
        TransactionSearchViewModel Search,
        IReadOnlyList<Transaction> Transactions,
        int TotalTransactions);
}
