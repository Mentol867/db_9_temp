using System;

namespace CarRentalApp.Models
{
    public class Car
    {
        public int CarId { get; set; }

        public int CategoryId { get; set; }

        public string Make { get; set; } = string.Empty;

        public string Model { get; set; } = string.Empty;

        public int Year { get; set; }

        public string LicensePlate { get; set; } = string.Empty;

        public bool IsAvailable { get; set; }
    }
}