using System.Collections.Generic;

namespace CinemaTicket.Models.Dto
{
    public class CinemaDto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? RoomNumber { get; set; }
        public int TotalRows { get; set; }
        public int SeatsPerRow { get; set; }
        public IEnumerable<ScreeningDto> Screenings { get; set; } = new List<ScreeningDto>();
    }
}
