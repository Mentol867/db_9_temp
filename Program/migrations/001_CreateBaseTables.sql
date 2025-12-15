CREATE TABLE CarCategories (
    CategoryId INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL UNIQUE,
    BaseDailyRate DECIMAL(10, 2) NOT NULL,
    CONSTRAINT CK_CarCategories_BaseDailyRate CHECK (BaseDailyRate > 0)
);

CREATE TABLE Customers (
    CustomerId INT IDENTITY(1,1) PRIMARY KEY,
    FirstName NVARCHAR(100) NOT NULL,
    LastName NVARCHAR(100) NOT NULL,
    DriverLicenseNumber NVARCHAR(50) NOT NULL UNIQUE,
    Email NVARCHAR(255) NULL,
    RegistrationDate DATETIME2 DEFAULT GETDATE()
);