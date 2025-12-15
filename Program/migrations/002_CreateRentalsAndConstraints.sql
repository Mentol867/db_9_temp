-- “аблиц€ автомоб≥л≥в
CREATE TABLE Cars (
    CarId INT IDENTITY(1,1) PRIMARY KEY,
    CategoryId INT NOT NULL,
    Make NVARCHAR(50) NOT NULL,
    Model NVARCHAR(50) NOT NULL,
    Year INT NOT NULL,
    LicensePlate NVARCHAR(20) NOT NULL UNIQUE,
    IsAvailable BIT NOT NULL DEFAULT 1,
    
    CONSTRAINT FK_Cars_CarCategories FOREIGN KEY (CategoryId) 
        REFERENCES CarCategories(CategoryId),
        
    -- ¬ал≥дац≥€: р≥к випуску авто адекватний
    CONSTRAINT CK_Cars_Year CHECK (Year >= 1990 AND Year <= YEAR(GETDATE()) + 1)
);

-- “аблиц€ оренд
CREATE TABLE Rentals (
    RentalId BIGINT IDENTITY(1,1) PRIMARY KEY,
    CarId INT NOT NULL,
    CustomerId INT NOT NULL,
    StartDate DATETIME2 NOT NULL,
    EndDate DATETIME2 NOT NULL,
    TotalCost DECIMAL(12, 2) NULL,
    Status NVARCHAR(20) NOT NULL DEFAULT 'Active', -- 'Active', 'Completed', 'Cancelled'

    CONSTRAINT FK_Rentals_Cars FOREIGN KEY (CarId) 
        REFERENCES Cars(CarId),
    CONSTRAINT FK_Rentals_Customers FOREIGN KEY (CustomerId) 
        REFERENCES Customers(CustomerId),

    -- ¬ал≥дац≥€: дата зак≥нченн€ п≥зн≥ше дати початку
    CONSTRAINT CK_Rentals_Dates CHECK (EndDate >= StartDate),
    -- ¬ал≥дац≥€: статус т≥льки з≥ списку дозволених
    CONSTRAINT CK_Rentals_Status CHECK (Status IN ('Active', 'Completed', 'Cancelled'))
);

CREATE TABLE Users (
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    Email NVARCHAR(255) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(MAX) NOT NULL, -- «бер≥гаЇмо т≥льки хеш, не пароль!
    Role NVARCHAR(20) NOT NULL DEFAULT 'Manager', -- 'Admin', 'Manager'
    CreatedAt DATETIME2 DEFAULT GETDATE(),

    CONSTRAINT CK_Users_Role CHECK (Role IN ('Admin', 'Manager'))
);