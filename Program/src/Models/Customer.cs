using System;

namespace CarRentalApp.Models
{
    public class Customer
    {
        public int CustomerId { get; set; }

        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string DriverLicenseNumber { get; set; } = string.Empty;

        public string? Email { get; set; }

        public DateTime RegistrationDate { get; set; }
    }
}