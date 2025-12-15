CREATE NONCLUSTERED INDEX IX_Cars_CategoryId_IsAvailable 
ON Cars (CategoryId, IsAvailable)
INCLUDE (Make, Model);

CREATE NONCLUSTERED INDEX IX_Rentals_CustomerId_Status 
ON Rentals (CustomerId, Status);

CREATE NONCLUSTERED INDEX IX_Rentals_CarId_Dates 
ON Rentals (CarId, StartDate, EndDate);