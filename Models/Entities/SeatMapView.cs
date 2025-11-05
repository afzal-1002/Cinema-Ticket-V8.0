using System.ComponentModel.DataAnnotations;
using System;

namespace CinemaTicket.Models.Entities
{
    public class SeatMapView
    {
        [Required]
        public int ScreeningId { get; set; }

        [Required]
    public string? SeatMapJson { get; set; }

    public string? MovieTitle { get; set; }    // Optional: Movie title for reference
        public DateTime StartTime { get; set; }   // Optional: Screening start time
        public DateTime EndTime { get; set; }     // Optional: Screening end time

        public int Rows { get; set; }
        public int SeatsPerRow { get; set; }

    public bool[,]? OccupiedSeats { get; set; }
    }
}