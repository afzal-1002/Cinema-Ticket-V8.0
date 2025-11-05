using System;

namespace CinemaTicket.Models.Dto
{
    public class ScreeningDto
    {
        public int Id { get; set; }
        public string? MovieTitle { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string? CinemaName { get; set; }
        public int AvailableSeats { get; set; }
    }
}
