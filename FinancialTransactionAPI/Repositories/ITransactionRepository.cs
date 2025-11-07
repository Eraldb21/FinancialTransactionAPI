namespace FinancialTransactionAPI.Repositories;

using FinancialTransactionAPI.Models;

public interface ITransactionRepository
{
    Task<Transaction> AddAsync(Transaction tx);
    Task<Transaction?> GetByIdAsync(int id, bool includeDeleted = false);
    Task<IEnumerable<Transaction>> GetAllAsync(
        string? customerName = null,
        string? customerEmail = null,
        string? customerPhone = null,
        DateTime? from = null,
        DateTime? to = null,
        TransactionStatus? status = null,
        TransactionType? type = null);
    Task UpdateAsync(Transaction tx);
    Task SoftDeleteAsync(int id);
    Task HardDeleteAsync(int id);
    Task VoidAsync(int id);
    Task<TransactionSummary> GetSummaryAsync(string? customerName = null, string? customerEmail = null, string? customerPhone = null, DateTime? from = null, DateTime? to = null);
    Task<bool> ExistsAsync(int id);

    // Customer helper methods used by service to resolve/create customers
    Task<Customer?> GetCustomerByIdAsync(int id);
    Task<Customer?> FindCustomerByEmailOrPhoneAsync(string? email, string? phone);
    Task<Customer> CreateCustomerAsync(Customer customer);
}

public record TransactionSummary(int TotalCount, decimal TotalCredits, decimal TotalDebits);
