
namespace FinancialTransactionAPI.DTOs;

public class TransactionDto
{
    public int TransactionId { get; set; }
    public decimal Amount { get; set; }
    public string TransactionType { get; set; } = null!;
    public DateTime TransactionDate { get; set; }
    public string? Description { get; set; }
    public string Status { get; set; } = null!;
    public int CustomerId { get; set; }
    public string? CustomerFullName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerAddress { get; set; }
    public string? CustomerEmail { get; set; }
}