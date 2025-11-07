namespace FinancialTransactionAPI.Models
{
    public class Customer
    {
        public int CustomerId  { get; set; }
        public string FullName { get; set; } = null!;
        public string Phone { get; set; } = null!;
        public string? Address { get; set; } = null!;
        public string? Email { get; set; } = null!;

        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    }
}
