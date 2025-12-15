using System;

namespace CarRentalApp.Models
{
    public class Rental
    {
        public long RentalId { get; set; }

        public int CarId { get; set; }

        public int CustomerId { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public decimal? TotalCost { get; set; }

        public string Status { get; set; } = "Active";
    }
}