using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System;

namespace CinemaTicket.Models.Entities
{
    public class Reservation
    {
        public int Id { get; set; }

        // MANY RESERVATIONS → ONE USER
        [Required]
        public int UserId { get; set; }
        [ForeignKey("UserId")]
    public User? User { get; set; }

        // MANY RESERVATIONS → ONE SCREENING
        [Required]
        public int ScreeningId { get; set; }
        [ForeignKey("ScreeningId")]
    public Screening? Screening { get; set; }

        // e.g. "A5", "B10"
        [Required]
        [MaxLength(5)]
    public string? SeatNumber { get; set; }
    }
}

