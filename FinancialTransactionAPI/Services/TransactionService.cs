using FinancialTransactionAPI.DTOs;
using FinancialTransactionAPI.Models;
using FinancialTransactionAPI.Repositories;

namespace FinancialTransactionAPI.Services;

public class TransactionService : ITransactionService
{
    private readonly ITransactionRepository _repo;
    public TransactionService(ITransactionRepository repo) => _repo = repo;

    public async Task<TransactionDto> CreateAsync(CreateTransactionDto dto)
    {
        // Require either existing CustomerId or at least email/phone to identify/create customer.
        if (!dto.CustomerId.HasValue && string.IsNullOrWhiteSpace(dto.CustomerEmail) && string.IsNullOrWhiteSpace(dto.CustomerPhone))
            throw new InvalidOperationException("Provide a CustomerId or at least a CustomerEmail or CustomerPhone to identify the customer.");

        Customer? resolvedCustomer = null;

        if (dto.CustomerId.HasValue && dto.CustomerId.Value > 0)
        {
            resolvedCustomer = await _repo.GetCustomerByIdAsync(dto.CustomerId.Value);
            if (resolvedCustomer == null)
                throw new InvalidOperationException($"Customer with id {dto.CustomerId.Value} does not exist.");
        }
        else
        {
            // try to find existing by email or phone
            resolvedCustomer = await _repo.FindCustomerByEmailOrPhoneAsync(dto.CustomerEmail, dto.CustomerPhone);

            if (resolvedCustomer == null)
            {
                // create new customer
                var newCust = new Customer
                {
                    FullName = dto.CustomerFullName ?? "Unknown",
                    Phone = dto.CustomerPhone ?? string.Empty,
                    Address = dto.CustomerAddress,
                    Email = dto.CustomerEmail
                };

                resolvedCustomer = await _repo.CreateCustomerAsync(newCust);
            }
        }

        var tx = new Transaction
        {
            Amount = dto.Amount,
            TransactionType = Enum.Parse<TransactionType>(dto.TransactionType, true),
            TransactionDate = DateTime.Now,
            Status = Enum.Parse<TransactionStatus>(dto.Status, true),
            Description = dto.Description,
            CustomerId = resolvedCustomer.CustomerId,
            Customer = resolvedCustomer
        };

        var created = await _repo.AddAsync(tx);
        return ToDto(created);
    }

    public async Task<IEnumerable<TransactionDto>> GetAllAsync(string? customerName = null, string? customerEmail = null, string? customerPhone = null, DateTime? from = null, DateTime? to = null, string? status = null, string? type = null)
    {
        TransactionStatus? st = null;
        TransactionType? tt = null;
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<TransactionStatus>(status, true, out var s)) st = s;
        if (!string.IsNullOrWhiteSpace(type) && Enum.TryParse<TransactionType>(type, true, out var t)) tt = t;

        var list = await _repo.GetAllAsync(customerName, customerEmail, customerPhone, from, to, st, tt);
        return list.Select(ToDto);
    }

    public async Task<TransactionDto?> GetByIdAsync(int id)
    {
        var tx = await _repo.GetByIdAsync(id);
        return tx == null ? null : ToDto(tx);
    }

    public async Task<bool> UpdateAsync(int id, UpdateTransactionDto dto)
    {
        // Update must NOT change customer information or CustomerId.
        var existing = await _repo.GetByIdAsync(id, includeDeleted: true);
        if (existing == null) return false;

        // Only update transaction fields
        existing.Amount = dto.Amount;
        existing.TransactionType = Enum.Parse<TransactionType>(dto.TransactionType, true);
        existing.TransactionDate = dto.TransactionDate;
        existing.Status = Enum.Parse<TransactionStatus>(dto.Status, true);
        existing.Description = dto.Description;
        existing.UpdatedAt = DateTime.Now;

        // NOTE: intentionally do NOT touch existing.Customer or existing.CustomerId here.

        await _repo.UpdateAsync(existing);
        return true;
    }

    public async Task<bool> SoftDeleteAsync(int id)
    {
        if (!await _repo.ExistsAsync(id)) return false;
        await _repo.SoftDeleteAsync(id);
        return true;
    }

    public async Task<bool> HardDeleteAsync(int id)
    {
        if (!await _repo.ExistsAsync(id)) return false;
        await _repo.HardDeleteAsync(id);
        return true;
    }

    public async Task<bool> VoidAsync(int id)
    {
        if (!await _repo.ExistsAsync(id)) return false;
        await _repo.VoidAsync(id);
        return true;
    }

    public async Task<TransactionSummaryDto> GetSummaryAsync(string? customerName = null, string? customerEmail = null, string? customerPhone = null, DateTime? from = null, DateTime? to = null)
    {
        var sum = await _repo.GetSummaryAsync(customerName, customerEmail, customerPhone, from, to);
        return new TransactionSummaryDto
        {
            TotalTransactions = sum.TotalCount,
            TotalCredits = sum.TotalCredits,
            TotalDebits = sum.TotalDebits,
            NetBalance = sum.TotalCredits - sum.TotalDebits
        };
    }

    private static TransactionDto ToDto(Transaction t) => new()
    {
        TransactionId = t.TransactionId,
        Amount = t.Amount,
        TransactionType = t.TransactionType.ToString(),
        TransactionDate = t.TransactionDate,
        Description = t.Description,
        Status = t.Status.ToString(),
        CustomerId = t.CustomerId,
        CustomerFullName = t.Customer?.FullName,
        CustomerPhone = t.Customer?.Phone,
        CustomerAddress = t.Customer?.Address,
        CustomerEmail = t.Customer?.Email
    };
}