using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CinemaTicket.Models.Entities
{
    public class Screening
    {
        public int Id { get; set; }

        // MANY SCREENINGS → ONE CINEMA
        [Required]
        public int CinemaId { get; set; }
        [ForeignKey("CinemaId")]
    public Cinema? Cinema { get; set; }

        // e.g. "Inception", "The Dark Knight"
        [Required]
        [MaxLength(200)]
    public string? MovieTitle { get; set; }

        [Required]
        public DateTime StartTime { get; set; }

        [Required]
        public DateTime EndTime { get; set; }

        // ONE SCREENING → MANY RESERVATIONS
        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

        public int Rows => Cinema?.TotalRows ?? 0;
        public int SeatsPerRow => Cinema?.SeatsPerRow ?? 0;
    }
}