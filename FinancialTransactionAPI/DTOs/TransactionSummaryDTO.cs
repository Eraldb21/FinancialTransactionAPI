namespace FinancialTransactionAPI.DTOs;

public class TransactionSummaryDto
{
    public int TotalTransactions { get; set; }
    public decimal TotalCredits { get; set; }
    public decimal TotalDebits { get; set; }
    public decimal NetBalance { get; set; } // credits - debits
}
