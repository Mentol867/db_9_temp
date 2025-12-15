using System;

namespace CarRentalApp.Models
{
    public class CarCategory
    {
        public int CategoryId { get; set; }

        public string Name { get; set; } = string.Empty;

        public decimal BaseDailyRate { get; set; }
    }
}