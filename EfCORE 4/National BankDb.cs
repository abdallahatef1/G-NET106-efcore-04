using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace EfCORE_4
{
    internal class National_BankDb:DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer("Server=.;Database=National Bank Management System;Trusted_Connection=true;TrustServerCertificate=true");
        }
        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.Entity<Manager>(e =>
            {
                e.Property(x => x.FullName).IsRequired().HasMaxLength(100);
                e.Property(x => x.Email).IsRequired().HasMaxLength(100);
                e.Property(x => x.PhoneNumber).IsRequired().HasMaxLength(20);
            });

            builder.Entity<Branch>(e =>
            {
                e.HasKey(x => x.Code);
                e.Property(x => x.Code).HasMaxLength(10);
                e.Property(x => x.Name).IsRequired().HasMaxLength(100);
                e.Property(x => x.Address).IsRequired().HasMaxLength(200);
                e.Property(x => x.PhoneNumber).IsRequired().HasMaxLength(20);

                // 1:1 (Manage)
                e.HasOne(x => x.Manager)
                 .WithOne(m => m.Branch)
                 .HasForeignKey<Branch>(x => x.ManagerId)
                 .OnDelete(DeleteBehavior.Restrict);

                // 1:M (Belong)
                e.HasMany(x => x.Accounts)
                 .WithOne(a => a.Branch)
                 .HasForeignKey(a => a.BranchCode)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Customer>(e =>
            {
                e.Property(x => x.FullName).IsRequired().HasMaxLength(100);
                e.Property(x => x.NationalId).IsRequired().HasMaxLength(14);
                e.HasIndex(x => x.NationalId).IsUnique();
                e.Property(x => x.Email).IsRequired().HasMaxLength(100);
                e.Property(x => x.PhoneNumber).IsRequired().HasMaxLength(20);
                e.Property(x => x.Address).IsRequired().HasMaxLength(200);
                e.Property(x => x.DateOfBirth).HasColumnType("date");
                e.Property(x => x.CustomerType).HasConversion<string>().HasMaxLength(20);
            });

            builder.Entity<Account>(e =>
            {
                e.HasKey(x => x.AccountNumber);
                e.Property(x => x.AccountNumber).HasMaxLength(20);
                e.Property(x => x.CurrentBalance).HasPrecision(18, 2);
                e.Property(x => x.OpeningDate).HasColumnType("date");
                e.Property(x => x.AccountType).HasConversion<string>().HasMaxLength(20);
            });

            // Have (M:M)
            builder.Entity<CustomerAccount>(e =>
            {
                e.HasKey(x => new { x.CustomerId, x.AccountNumber });
                e.Property(x => x.OwnershipType).HasConversion<string>().HasMaxLength(20);
                e.Property(x => x.AccountStatus).HasConversion<string>().HasMaxLength(20);

                e.HasOne(x => x.Customer)
                 .WithMany(c => c.CustomerAccounts)
                 .HasForeignKey(x => x.CustomerId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(x => x.Account)
                 .WithMany(a => a.CustomerAccounts)
                 .HasForeignKey(x => x.AccountNumber)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // Related (1:M)
            builder.Entity<Transaction>(e =>
            {
                e.HasKey(x => x.TransactionNumber);
                e.Property(x => x.Amount).HasPrecision(18, 2);
                e.Property(x => x.Note).HasMaxLength(250);
                e.Property(x => x.TransactionType).HasConversion<string>().HasMaxLength(20);

                e.HasOne(x => x.Account)
                 .WithMany(a => a.Transactions)
                 .HasForeignKey(x => x.AccountNumber)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // Seeding
            builder.Entity<Manager>().HasData(
                new Manager { Id = 1, FullName = "Khaled Hassan", Email = "khaled.hassan@nbank.com", PhoneNumber = "01011111111", HireDate = new DateTime(2015, 3, 1) },
                new Manager { Id = 2, FullName = "Sara Mostafa", Email = "sara.mostafa@nbank.com", PhoneNumber = "01022222222", HireDate = new DateTime(2018, 9, 15) });

            builder.Entity<Branch>().HasData(
                new Branch { Code = "CAI-01", Name = "Cairo Main Branch", Address = "1 Tahrir Square, Cairo", PhoneNumber = "0225550001", ManagerId = 1 },
                new Branch { Code = "ALX-01", Name = "Alexandria Branch", Address = "10 Corniche Road, Alexandria", PhoneNumber = "0345550002", ManagerId = 2 });
        }
        public DbSet<Branch> Branches => Set<Branch>();
        public DbSet<Manager> Managers => Set<Manager>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Account> Accounts => Set<Account>();
        public DbSet<CustomerAccount> CustomerAccounts => Set<CustomerAccount>();
        public DbSet<Transaction> Transactions => Set<Transaction>();
    }
}
