using System.ComponentModel.DataAnnotations;

namespace CinemaTicket.Models.Entities
{
    public class Reservation
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int ScreeningId { get; set; }
        public string SeatNumber { get; set; } = string.Empty;
        
        // Optimistic locking: TIMESTAMP column
        [Timestamp]
        public DateTime RowVersion { get; set; }
        
        // Navigation properties
        public User? User { get; set; }
        public Screening? Screening { get; set; }
    }
}

