using FinancialTransactionAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace FinancialTransactionAPI.Data
{
    public class ApplicationDBContext : DbContext
    {
        public ApplicationDBContext(DbContextOptions<ApplicationDBContext> options) : base(options)
        {
        }

        public DbSet<Customer> Customers { get; set; }
        public DbSet<Transaction> Transactions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Customer>(b =>
            {
                b.HasKey(c => c.CustomerId);
                b.Property(c => c.FullName).IsRequired().HasMaxLength(200);
                b.Property(c => c.Phone).IsRequired().HasMaxLength(50);
                b.Property(c => c.Address).HasMaxLength(500);
                b.Property(c => c.Email).HasMaxLength(200);
                b.HasIndex(c => c.Email);

                // Unique indexes to help dedup and protect against concurrent inserts.
                // SQL Server allows multiple NULLs in a unique index; ensure your clients provide email/phone when you want dedup.
                b.HasIndex(c => c.Email).IsUnique();
                b.HasIndex(c => c.Phone).IsUnique();
            });


            modelBuilder.Entity<Transaction>(b =>
            {
                b.HasKey(t => t.TransactionId);
                b.Property(t => t.Amount).HasColumnType("decimal(18,2)");
                // store enums as strings for readability
                b.Property(t => t.TransactionType).HasConversion<string>().HasMaxLength(20);
                b.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);

                // relationship: one customer -> many transactions
                b.HasOne(t => t.Customer)
                 .WithMany(c => c.Transactions)
                 .HasForeignKey(t => t.CustomerId)
                 .OnDelete(DeleteBehavior.Restrict); // prevent cascade deletes by default

                // soft-delete filter: exclude IsDeleted by default
                b.HasQueryFilter(t => !t.IsDeleted);
            });

            base.OnModelCreating(modelBuilder);
            // Configure entity relationships and constraints here if needed
        }

    }
}
