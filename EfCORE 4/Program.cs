using Microsoft.EntityFrameworkCore;

namespace EfCORE_4
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            using National_BankDb dbContext = new National_BankDb();

            while (true)
            {
                #region Menu
                Console.Clear();
                Console.WriteLine("========================================");
                Console.WriteLine("    National Bank - Management");
                Console.WriteLine("========================================");
                Console.WriteLine("  1) Add a new Customer");
                Console.WriteLine("  2) Open a new Account for a Customer");
                Console.WriteLine("  3) Update Account Status (Active / Closed)");
                Console.WriteLine("  4) Remove an Account from a Customer");
                Console.WriteLine("  5) List all Customers (with accounts)");
                Console.WriteLine("  0) Exit");
                Console.WriteLine("----------------------------------------");
                Console.Write("  Enter choice: ");

                string? choice = Console.ReadLine();
                #endregion

                if (choice == "0") break;

                switch (choice)
                {
                    case "1": await AddCustomer(dbContext); break;
                    case "2": await OpenAccount(dbContext); break;
                    case "3": await UpdateStatus(dbContext); break;
                    case "4": await RemoveAccount(dbContext); break;
                    case "5": await ListCustomers(dbContext); break;
                    default: Console.WriteLine("Invalid choice."); break;
                }

                Console.WriteLine();
                Console.WriteLine("Press any key to return to the menu...");
                Console.ReadKey(true);
            }

            Console.WriteLine("Goodbye!");
        }
        #region 1) Add Customer
        static async Task AddCustomer(National_BankDb dbContext)
        {
            Console.WriteLine("--- Add New Customer ---");

            string name = ReadText("Full Name");
            string nationalId = ReadText("National ID");

            if (await dbContext.Customers.AnyAsync(C => C.NationalId == nationalId))
            {
                Console.WriteLine("A customer with this National ID already exists.");
                return;
            }

            DateTime dob = ReadDate("Date of Birth (yyyy-MM-dd)");

            string email;
            while (true)
            {
                email = ReadText("Email");
                if (email.Contains('@')) break;
                Console.WriteLine("Email must contain @.");
            }

            string phone = ReadText("Phone");
            string address = ReadText("Address");

            Console.WriteLine("Customer Type:");
            Console.WriteLine("    1) Individual");
            Console.WriteLine("    2) Business");
            int type = ReadChoice(1, 2);

            Customer customer = new Customer()
            {
                FullName = name,
                NationalId = nationalId,
                DateOfBirth = dob,
                Email = email,
                PhoneNumber = phone,
                Address = address,
                CustomerType = (CustomerType)type
            };

            dbContext.Customers.Add(customer);   
            await dbContext.SaveChangesAsync();  

            Console.WriteLine($"Customer created successfully. CustomerId = {customer.Id}");
        }
        #endregion
        #region 2) Open Account
        static async Task OpenAccount(National_BankDb dbContext)
        {
            Console.WriteLine("--- Open New Account ---");

            string accNumber = ReadText("Account Number");

            Console.WriteLine("Account Type:");
            Console.WriteLine("    1) Savings");
            Console.WriteLine("    2) Current");
            Console.WriteLine("    3) Business");
            int accType = ReadChoice(1, 3);

            string branchCode = ReadText("Branch Code").ToUpper();
            int customerId = ReadInt("Customer Id");

            Console.WriteLine("Ownership Role:");
            Console.WriteLine("    1) Primary");
            Console.WriteLine("    2) CoHolder");
            int role = ReadChoice(1, 2);

            Console.WriteLine($"Validating branch '{branchCode}' and customer #{customerId}...");

            if (!await dbContext.Branches.AnyAsync(B => B.Code == branchCode))
            {
                Console.WriteLine("Branch does not exist.");
                return;
            }

            if (!await dbContext.Customers.AnyAsync(C => C.Id == customerId))
            {
                Console.WriteLine("Customer does not exist.");
                return;
            }

            // create the account only if it does not exist yet (joint accounts reuse it)
            if (!await dbContext.Accounts.AnyAsync(A => A.AccountNumber == accNumber))
            {
                Account account = new Account()
                {
                    AccountNumber = accNumber,
                    AccountType = (AccountType)accType,
                    BranchCode = branchCode,
                    OpeningDate = DateTime.Today,
                    CurrentBalance = 0
                };
                dbContext.Accounts.Add(account);
            }
            else if (await dbContext.CustomerAccounts.AnyAsync(CA => CA.AccountNumber == accNumber && CA.CustomerId == customerId))
            {
                Console.WriteLine("This customer is already linked to this account.");
                return;
            }

            CustomerAccount customerAccount = new CustomerAccount()
            {
                CustomerId = customerId,
                AccountNumber = accNumber,
                OwnershipType = (OwnershipType)role,
                OwnershipStartDate = DateTime.Today,
                AccountStatus = AccountStatus.Active
            };
            dbContext.CustomerAccounts.Add(customerAccount);

            await dbContext.SaveChangesAsync();

            Console.WriteLine($"Account '{accNumber}' created and linked to customer {customerId} as {(OwnershipType)role} owner.");
        }
        #endregion
        #region 3) Update Account Status
        static async Task UpdateStatus(National_BankDb dbContext)
        {
            Console.WriteLine("--- Update Account Status ---");

            string accNumber = ReadText("Account Number");
            int customerId = ReadInt("Customer Id");

            // Unchanged => Modified => Unchanged after SaveChanges()
            var customerAccount = await dbContext.CustomerAccounts
                .FirstOrDefaultAsync(CA => CA.AccountNumber == accNumber && CA.CustomerId == customerId);

            if (customerAccount is null)
            {
                Console.WriteLine("Account link not found.");
                return;
            }

            Console.WriteLine("New Status:");
            Console.WriteLine("    1) Active");
            Console.WriteLine("    2) Closed");
            int status = ReadChoice(1, 2);

            customerAccount.AccountStatus = (AccountStatus)status; 
            await dbContext.SaveChangesAsync();                   

            Console.WriteLine($"Status updated to {customerAccount.AccountStatus}.");
        }
        #endregion

        #region 4) Remove Account From Customer
        static async Task RemoveAccount(National_BankDb dbContext)
        {
            Console.WriteLine("--- Remove Account From Customer ---");

            string accNumber = ReadText("Account Number");
            int customerId = ReadInt("Customer Id");

            // Unchanged => Deleted => Detached After SaveChanges
            var customerAccount = await dbContext.CustomerAccounts
                .FirstOrDefaultAsync(CA => CA.AccountNumber == accNumber && CA.CustomerId == customerId);

            if (customerAccount is null)
            {
                Console.WriteLine("Account link not found.");
                return;
            }

            dbContext.CustomerAccounts.Remove(customerAccount); //Entity State => Deleted
            await dbContext.SaveChangesAsync();                 //Delete Statement
            Console.WriteLine("Ownership link deleted.");

            if (!await dbContext.CustomerAccounts.AnyAsync(CA => CA.AccountNumber == accNumber))
            {
                var account = await dbContext.Accounts.FirstOrDefaultAsync(A => A.AccountNumber == accNumber);
                if (account is not null)
                {
                    dbContext.Accounts.Remove(account);
                    await dbContext.SaveChangesAsync();
                    Console.WriteLine($"That was the last owner - account '{accNumber}' was also removed.");
                }
            }
        }
        #endregion
        #region 5) List Customers (Eager Loading)
        static async Task ListCustomers(National_BankDb dbContext)
        {
            Console.WriteLine("--- All Customers ---");
            Console.WriteLine();

            //Eager Loading => One Query With Joins
            var customers = await dbContext.Customers
                .Include(C => C.CustomerAccounts)
                    .ThenInclude(CA => CA.Account)
                        .ThenInclude(A => A.Branch)
                .ToListAsync();

            foreach (var customer in customers)
            {
                Console.WriteLine($"  #{customer.Id} {customer.FullName} ({customer.CustomerType})");

                if (customer.CustomerAccounts.Count == 0)
                {
                    Console.WriteLine("      (no accounts)");
                    continue;
                }

                foreach (var ca in customer.CustomerAccounts)
                {
                    Console.WriteLine(
                        $"      {ca.Account.AccountNumber,-10} {ca.Account.AccountType,-9} " +
                        $"Balance: {ca.Account.CurrentBalance,12:N2}   " +
                        $"{ca.OwnershipType,-8} {ca.AccountStatus,-7} @ {ca.Account.Branch.Name}");
                }
            }
        }
        #endregion
        #region Input Helpers
        static string ReadText(string label)
        {
            while (true)
            {
                Console.Write($"{label}: ");
                string? input = Console.ReadLine()?.Trim();

                if (!string.IsNullOrEmpty(input)) return input;
                Console.WriteLine("This field is required.");
            }
        }

        static int ReadInt(string label)
        {
            while (true)
            {
                Console.Write($"{label}: ");
                if (int.TryParse(Console.ReadLine(), out int value) && value > 0) return value;
                Console.WriteLine("Please enter a valid number.");
            }
        }

        static DateTime ReadDate(string label)
        {
            while (true)
            {
                Console.Write($"{label}: ");
                if (DateTime.TryParse(Console.ReadLine(), out DateTime date) && date < DateTime.Today) return date;
                Console.WriteLine("Invalid date. Use yyyy-MM-dd (example: 2000-01-25).");
            }
        }

        static int ReadChoice(int min, int max)
        {
            while (true)
            {
                Console.Write("  Choice: ");
                if (int.TryParse(Console.ReadLine(), out int value) && value >= min && value <= max) return value;
                Console.WriteLine($"Please enter a number from {min} to {max}.");
            }
        }
        #endregion


    }

}
