using Microsoft.EntityFrameworkCore;
using FinancialTransactionAPI.Data;
using FinancialTransactionAPI.Models;

namespace FinancialTransactionAPI.Repositories;

public class TransactionRepository : ITransactionRepository
{
    private readonly ApplicationDBContext _db;
    public TransactionRepository(ApplicationDBContext db) => _db = db;

    public async Task<Transaction> AddAsync(Transaction tx)
    {
        // If a CustomerId was provided but no Customer navigation, ensure it exists and attach.
        if (tx.Customer == null && tx.CustomerId > 0)
        {
            var existingCust = await _db.Customers.FindAsync(tx.CustomerId);
            if (existingCust == null)
                throw new InvalidOperationException($"Customer with id {tx.CustomerId} does not exist.");
            tx.Customer = existingCust; // attach existing so FK is valid
        }

        // If a nested customer object is provided and not persisted, try to reuse by email/phone or create it.
        if (tx.Customer != null && tx.Customer.CustomerId == 0)
        {
            Customer? existing = null;

            if (!string.IsNullOrWhiteSpace(tx.Customer.Email))
            {
                existing = await _db.Customers.FirstOrDefaultAsync(c => c.Email == tx.Customer.Email);
            }

            if (existing == null && !string.IsNullOrWhiteSpace(tx.Customer.Phone))
            {
                existing = await _db.Customers.FirstOrDefaultAsync(c => c.Phone == tx.Customer.Phone);
            }

            if (existing != null)
            {
                // reuse existing customer
                tx.CustomerId = existing.CustomerId;
                tx.Customer = existing;
            }
            else
            {
                // Add the new customer and save to get its id before adding transaction
                _db.Customers.Add(tx.Customer);
                try
                {
                    await _db.SaveChangesAsync();
                    tx.CustomerId = tx.Customer.CustomerId;
                }
                catch (DbUpdateException)
                {
                    // Concurrency / unique constraint race: detach attempted customer and try to resolve again
                    _db.Entry(tx.Customer).State = EntityState.Detached;

                    if (!string.IsNullOrWhiteSpace(tx.Customer.Email))
                        existing = await _db.Customers.FirstOrDefaultAsync(c => c.Email == tx.Customer.Email);

                    if (existing == null && !string.IsNullOrWhiteSpace(tx.Customer.Phone))
                        existing = await _db.Customers.FirstOrDefaultAsync(c => c.Phone == tx.Customer.Phone);

                    if (existing != null)
                    {
                        tx.CustomerId = existing.CustomerId;
                        tx.Customer = existing;
                    }
                    else
                    {
                        throw;
                    }
                }
            }
        }

        // Now add the transaction (CustomerId should be set or Customer is tracked)
        _db.Transactions.Add(tx);
        await _db.SaveChangesAsync();
        return tx;
    }

    public async Task<Transaction?> GetByIdAsync(int id, bool includeDeleted = false)
    {
        IQueryable<Transaction> q = _db.Transactions.Include(t => t.Customer);

        if (includeDeleted)
            q = q.IgnoreQueryFilters();

        return await q.FirstOrDefaultAsync(t => t.TransactionId == id);
    }

    public async Task<IEnumerable<Transaction>> GetAllAsync(string? customerName = null, string? customerEmail = null, string? customerPhone = null, DateTime? from = null, DateTime? to = null, TransactionStatus? status = null, TransactionType? type = null)
    {
        IQueryable<Transaction> q = _db.Transactions.Include(t => t.Customer).AsQueryable();

        if (!string.IsNullOrWhiteSpace(customerName))
            q = q.Where(t => t.Customer.FullName.Contains(customerName!));
        if (!string.IsNullOrWhiteSpace(customerEmail))
            q = q.Where(t => t.Customer.Email.Contains(customerEmail!));
        if (!string.IsNullOrWhiteSpace(customerPhone))
            q = q.Where(t => t.Customer.Phone.Contains(customerPhone!));
        if (from.HasValue)
            q = q.Where(t => t.TransactionDate >= from.Value);
        if (to.HasValue)
            q = q.Where(t => t.TransactionDate <= to.Value);
        if (status.HasValue)
            q = q.Where(t => t.Status == status.Value);
        if (type.HasValue)
            q = q.Where(t => t.TransactionType == type.Value);

        return await q.OrderByDescending(t => t.TransactionDate).ToListAsync();
    }

    public async Task UpdateAsync(Transaction tx)
    {
        tx.UpdatedAt = DateTime.Now;
        _db.Transactions.Update(tx);
        await _db.SaveChangesAsync();
    }

    public async Task SoftDeleteAsync(int id)
    {
        var tx = await GetByIdAsync(id);
        if (tx == null) return;
        tx.IsDeleted = true;
        tx.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();
    }

    public async Task HardDeleteAsync(int id)
    {
        var tx = await GetByIdAsync(id, includeDeleted: true);
        if (tx == null) return;
        _db.Transactions.Remove(tx);
        await _db.SaveChangesAsync();
    }

    public async Task VoidAsync(int id)
    {
        var tx = await GetByIdAsync(id);
        if (tx == null) return;
        tx.Status = TransactionStatus.Voided;
        tx.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();
    }

    public async Task<TransactionSummary> GetSummaryAsync(string? customerName = null, string? customerEmail = null, string? customerPhone = null, DateTime? from = null, DateTime? to = null)
    {
        IQueryable<Transaction> q = _db.Transactions.Include(t => t.Customer).AsQueryable();

        if (!string.IsNullOrWhiteSpace(customerName))
            q = q.Where(t => t.Customer.FullName.Contains(customerName!));
        if (!string.IsNullOrWhiteSpace(customerEmail))
            q = q.Where(t => t.Customer.Email.Contains(customerEmail!));
        if (!string.IsNullOrWhiteSpace(customerPhone))
            q = q.Where(t => t.Customer.Phone.Contains(customerPhone!));
        if (from.HasValue)
            q = q.Where(t => t.TransactionDate >= from.Value);
        if (to.HasValue)
            q = q.Where(t => t.TransactionDate <= to.Value);

        var totalCount = await q.CountAsync();
        var totalCredits = await q.Where(t => t.TransactionType == TransactionType.Credit && t.Status == TransactionStatus.Successful).SumAsync(t => (decimal?)t.Amount) ?? 0m;
        var totalDebits = await q.Where(t => t.TransactionType == TransactionType.Debit && t.Status == TransactionStatus.Successful).SumAsync(t => (decimal?)t.Amount) ?? 0m;

        return new TransactionSummary(totalCount, totalCredits, totalDebits);
    }

    public async Task<bool> ExistsAsync(int id) =>
        await _db.Transactions.IgnoreQueryFilters().AnyAsync(t => t.TransactionId == id);

    // --- Customer helper implementations ---

    public async Task<Customer?> GetCustomerByIdAsync(int id)
    {
        return await _db.Customers.FindAsync(id);
    }

    public async Task<Customer?> FindCustomerByEmailOrPhoneAsync(string? email, string? phone)
    {
        if (!string.IsNullOrWhiteSpace(email))
        {
            var byEmail = await _db.Customers.FirstOrDefaultAsync(c => c.Email == email);
            if (byEmail != null) return byEmail;
        }

        if (!string.IsNullOrWhiteSpace(phone))
        {
            var byPhone = await _db.Customers.FirstOrDefaultAsync(c => c.Phone == phone);
            if (byPhone != null) return byPhone;
        }

        return null;
    }

    public async Task<Customer> CreateCustomerAsync(Customer customer)
    {
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        return customer;
    }
}