using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CinemaTicket.Models.Entities
{
    public class User
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
    public string? Username { get; set; }

        [Required]
        [MaxLength(100)]
    public string? Password { get; set; }

        [Required]
        [MaxLength(100)]
    public string? FirstName { get; set; }

        [Required]
        [MaxLength(100)]
    public string? LastName { get; set; }

        [Required]
        [EmailAddress]
        [MaxLength(255)]
    public string? Email { get; set; }

        [Required]
        [MaxLength(30)]
    public string? PhoneNumber { get; set; }

        // Admin / normal user flag
        public bool IsAdmin { get; set; }

        // Concurrency token for optimistic concurrency
        [System.ComponentModel.DataAnnotations.Timestamp]
        public byte[]? RowVersion { get; set; }

        // ONE USER → MANY RESERVATIONS
        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}