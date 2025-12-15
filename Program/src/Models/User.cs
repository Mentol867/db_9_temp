using System;

namespace CarRentalApp.Models
{
    public class User
    {
        public int UserId { get; set; }

        public string Email { get; set; } = string.Empty;

        public string PasswordHash { get; set; } = string.Empty;

        public string Role { get; set; } = "Manager";

        public DateTime CreatedAt { get; set; }
    }
}