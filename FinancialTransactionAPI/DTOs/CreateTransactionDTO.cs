using System;

namespace FinancialTransactionAPI.DTOs;

public class CreateTransactionDto
{
    public decimal Amount { get; set; }
    public string TransactionType { get; set; } = null!; // "Credit" | "Debit"
    //public DateTime TransactionDate { get; set; }
    public string? Description { get; set; }
    public string Status { get; set; } = "Successful"; // default

    // Either provide an existing CustomerId OR provide customer details to create a new customer
    public int? CustomerId { get; set; }
    public string? CustomerFullName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerAddress { get; set; }
    public string? CustomerEmail { get; set; }
}
