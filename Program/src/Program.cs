using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Dapper;

public class MigrationRunner
{
    private readonly string _connectionString;
    private readonly string _scriptsDirectory;

    public MigrationRunner(string connectionString, string scriptsDirectory)
    {
        _connectionString = connectionString;
        _scriptsDirectory = scriptsDirectory;
    }

    public void Run()
    {
        using (var connection = new SqlConnection(_connectionString))
        {
            connection.Open();

            // 1. Ініціалізація таблиці історії міграцій
            EnsureHistoryTableExists(connection);

            // 2. Отримання списку файлів (сортування важливе для послідовності)
            var migrationFiles = Directory.GetFiles(_scriptsDirectory, "*.sql")
                                          .OrderBy(f => f)
                                          .ToList();

            Console.WriteLine($"Found {migrationFiles.Count} migration files.");

            foreach (var file in migrationFiles)
            {
                var fileName = Path.GetFileName(file);
                var scriptContent = File.ReadAllText(file);
                var currentHash = ComputeSha256Hash(scriptContent);

                // 3. Перевірка статусу міграції
                var appliedMigration = GetAppliedMigration(connection, fileName);

                if (appliedMigration != null)
                {
                    // Міграція вже була виконана. Перевіряємо цілісність.
                    if (appliedMigration.FileHash != currentHash)
                    {
                        throw new InvalidOperationException(
                            $"INTEGRITY ERROR: Migration '{fileName}' has changed since it was applied. " +
                            $"Old Hash: {appliedMigration.FileHash}, New Hash: {currentHash}");
                    }

                    Console.WriteLine($"[SKIP] {fileName} (Already applied)");
                    continue;
                }

                // 4. Виконання нової міграції в транзакції
                ApplyMigration(connection, fileName, scriptContent, currentHash);
            }
        }
    }

    private void EnsureHistoryTableExists(SqlConnection connection)
    {
        string sql = @"
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'SchemaVersions')
            BEGIN
                CREATE TABLE SchemaVersions (
                    Id INT IDENTITY(1,1) PRIMARY KEY,
                    ScriptName NVARCHAR(255) NOT NULL UNIQUE,
                    AppliedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
                    FileHash CHAR(64) NOT NULL
                );
            END";

        using (var command = new SqlCommand(sql, connection))
        {
            command.ExecuteNonQuery();
        }
    }

    private AppliedMigrationInfo GetAppliedMigration(SqlConnection connection, string scriptName)
    {
        string sql = "SELECT ScriptName, FileHash FROM SchemaVersions WHERE ScriptName = @name";

        using (var command = new SqlCommand(sql, connection))
        {
            command.Parameters.AddWithValue("@name", scriptName);
            using (var reader = command.ExecuteReader())
            {
                if (reader.Read())
                {
                    return new AppliedMigrationInfo
                    {
                        ScriptName = reader["ScriptName"].ToString(),
                        FileHash = reader["FileHash"].ToString()
                    };
                }
            }
        }
        return null;
    }

    private void ApplyMigration(SqlConnection connection, string fileName, string sqlScript, string hash)
    {
        Console.WriteLine($"[APPLYING] {fileName}...");

        using (var transaction = connection.BeginTransaction())
        {
            try
            {
                // Виконання SQL скрипта
                using (var command = new SqlCommand(sqlScript, connection, transaction))
                {
                    command.ExecuteNonQuery();
                }

                // Запис в історію
                string insertSql = @"
                    INSERT INTO SchemaVersions (ScriptName, AppliedAt, FileHash) 
                    VALUES (@name, GETDATE(), @hash)";

                using (var command = new SqlCommand(insertSql, connection, transaction))
                {
                    command.Parameters.AddWithValue("@name", fileName);
                    command.Parameters.AddWithValue("@hash", hash);
                    command.ExecuteNonQuery();
                }

                transaction.Commit();
                Console.WriteLine($"[SUCCESS] {fileName} applied.");
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                Console.WriteLine($"[ERROR] Failed to apply {fileName}: {ex.Message}");
                throw; // Перериваємо процес, щоб не порушити послідовність
            }
        }
    }

    private string ComputeSha256Hash(string rawData)
    {
        using (SHA256 sha256Hash = SHA256.Create())
        {
            byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(rawData));
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < bytes.Length; i++)
            {
                builder.Append(bytes[i].ToString("x2"));
            }
            return builder.ToString();
        }
    }

    // DTO для збереження інформації про міграцію
    private class AppliedMigrationInfo
    {
        public string ScriptName { get; set; }
        public string FileHash { get; set; }
    }
}

public class DatabaseRepository
{
    private readonly string _connectionString;

    public DatabaseRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public void AddCar(CarRentalApp.Models.Car car)
    {
        using (var connection = new SqlConnection(_connectionString))
        {
            connection.Open();
            var sql = @"INSERT INTO Cars (CategoryId, Make, Model, Year, LicensePlate, IsAvailable)
                        VALUES (@CategoryId, @Make, @Model, @Year, @LicensePlate, @IsAvailable)";
            connection.Execute(sql, car);
            Console.WriteLine("Car added successfully!");
        }
    }

    public void AddCustomer(CarRentalApp.Models.Customer customer)
    {
        using (var connection = new SqlConnection(_connectionString))
        {
            connection.Open();
            var sql = @"INSERT INTO Customers (FirstName, LastName, DriverLicenseNumber, Email, RegistrationDate)
                        VALUES (@FirstName, @LastName, @DriverLicenseNumber, @Email, @RegistrationDate)";
            connection.Execute(sql, customer);
            Console.WriteLine("Customer added successfully!");
        }
    }

    public void AddRental(CarRentalApp.Models.Rental rental)
    {
        using (var connection = new SqlConnection(_connectionString))
        {
            connection.Open();
            var sql = @"INSERT INTO Rentals (CarId, CustomerId, StartDate, EndDate, Status)
                        VALUES (@CarId, @CustomerId, @StartDate, @EndDate, @Status)";
            connection.Execute(sql, rental);
            Console.WriteLine("Rental added successfully!");
        }
    }

    public void ListCars()
    {
        using (var connection = new SqlConnection(_connectionString))
        {
            connection.Open();
            var cars = connection.Query<CarRentalApp.Models.Car>("SELECT * FROM Cars").ToList();
            Console.WriteLine("\n=== Cars ===");
            foreach (var car in cars)
            {
                Console.WriteLine($"ID: {car.CarId}, Make: {car.Make}, Model: {car.Model}, Year: {car.Year}, Available: {car.IsAvailable}");
            }
        }
    }

    public void ListCustomers()
    {
        using (var connection = new SqlConnection(_connectionString))
        {
            connection.Open();
            var customers = connection.Query<CarRentalApp.Models.Customer>("SELECT * FROM Customers").ToList();
            Console.WriteLine("\n=== Customers ===");
            foreach (var customer in customers)
            {
                Console.WriteLine($"ID: {customer.CustomerId}, Name: {customer.FirstName} {customer.LastName}");
            }
        }
    }

    public void ListRentals()
    {
        using (var connection = new SqlConnection(_connectionString))
        {
            connection.Open();
            var rentals = connection.Query<CarRentalApp.Models.Rental>("SELECT * FROM Rentals").ToList();
            Console.WriteLine("\n=== Rentals ===");
            foreach (var rental in rentals)
            {
                Console.WriteLine($"ID: {rental.RentalId}, Car: {rental.CarId}, Customer: {rental.CustomerId}, Status: {rental.Status}");
            }
        }
    }
}

class Program
{
    static void Main(string[] args)
    {
        try
        {
            // Load configuration
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true)
                .AddUserSecrets<Program>(optional: true)
                .AddEnvironmentVariables()
                .Build();

            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Server=(localdb)\\MSSQLLocalDB;Database=CarRentalDB;Trusted_Connection=True;";

            Console.WriteLine("Car Rental Management System");
            Console.WriteLine("============================\n");

            // Run database migrations
            Console.WriteLine("Running database migrations...");
            var migrationRunner = new MigrationRunner(connectionString, Path.Combine(Directory.GetCurrentDirectory(), "migrations"));
            migrationRunner.Run();
            Console.WriteLine("Migrations completed successfully!\n");

            // Create repository for database operations
            var repository = new DatabaseRepository(connectionString);

            // Demonstrate basic operations
            Console.WriteLine("Adding sample data...");

            // Add a car category
            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();
                connection.Execute("INSERT INTO CarCategories (Name, BaseDailyRate) VALUES ('Economy', 50.00)");
                connection.Execute("INSERT INTO CarCategories (Name, BaseDailyRate) VALUES ('SUV', 80.00)");
                Console.WriteLine("Car categories added!\n");
            }

            // Add cars
            repository.AddCar(new CarRentalApp.Models.Car {
                CategoryId = 1,
                Make = "Toyota",
                Model = "Corolla",
                Year = 2022,
                LicensePlate = "AB12345",
                IsAvailable = true
            });

            repository.AddCar(new CarRentalApp.Models.Car {
                CategoryId = 2,
                Make = "Ford",
                Model = "Explorer",
                Year = 2021,
                LicensePlate = "CD67890",
                IsAvailable = true
            });

            // Add customers
            repository.AddCustomer(new CarRentalApp.Models.Customer {
                FirstName = "John",
                LastName = "Doe",
                DriverLicenseNumber = "DL123456",
                Email = "john@example.com",
                RegistrationDate = DateTime.Now
            });

            repository.AddCustomer(new CarRentalApp.Models.Customer {
                FirstName = "Jane",
                LastName = "Smith",
                DriverLicenseNumber = "DL789012",
                Email = "jane@example.com",
                RegistrationDate = DateTime.Now
            });

            // Add rentals
            repository.AddRental(new CarRentalApp.Models.Rental {
                CarId = 1,
                CustomerId = 1,
                StartDate = DateTime.Now,
                EndDate = DateTime.Now.AddDays(7),
                Status = "Active"
            });

            // Display all data
            repository.ListCars();
            repository.ListCustomers();
            repository.ListRentals();

            Console.WriteLine("\n============================");
            Console.WriteLine("Project is working successfully!");
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            Console.WriteLine("\nMake sure you have SQL Server LocalDB installed and running.");
            Console.WriteLine("To install: dotnet tool install --global dotnet-sql-server-db");
            Console.WriteLine("To start: sqlcmd -S (localdb)\\MSSQLLocalDB");
            Console.ReadKey();
        }
    }
}