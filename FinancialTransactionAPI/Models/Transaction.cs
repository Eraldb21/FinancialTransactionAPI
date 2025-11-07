namespace FinancialTransactionAPI.Models
{
    public enum TransactionType
    {
        Credit,
        Debit
    }

    public enum TransactionStatus
    {
        Successful,
        Failed,
        Voided
    }
    public class Transaction
    {
        public int TransactionId { get; set; }     
        public decimal Amount { get; set; }
        public TransactionType TransactionType { get; set; }
        public DateTime TransactionDate { get; set; }
        public string? Description { get; set; }
        public TransactionStatus Status { get; set; }
        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = null!;

        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }
    }
}
