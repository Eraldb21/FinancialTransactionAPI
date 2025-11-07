using FinancialTransactionAPI.DTOs;

namespace FinancialTransactionAPI.Services;

public interface ITransactionService
{
    Task<TransactionDto> CreateAsync(CreateTransactionDto dto);
    Task<IEnumerable<TransactionDto>> GetAllAsync(string? customerName = null, string? customerEmail = null, string? customerPhone = null, DateTime? from = null, DateTime? to = null, string? status = null, string? type = null);
    Task<TransactionDto?> GetByIdAsync(int id);
    Task<bool> UpdateAsync(int id, UpdateTransactionDto dto);
    Task<bool> SoftDeleteAsync(int id);
    Task<bool> HardDeleteAsync(int id);
    Task<bool> VoidAsync(int id);
    Task<TransactionSummaryDto> GetSummaryAsync(string? customerName = null, string? customerEmail = null, string? customerPhone = null, DateTime? from = null, DateTime? to = null);
}
