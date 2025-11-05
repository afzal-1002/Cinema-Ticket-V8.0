using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace CinemaTicket.Models.Entities
{
    // Singular entity name: Cinema (DbContext uses DbSet<Cinema>)
    public class Cinema
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(150)]
    public string? Name { get; set; }

        // e.g. "Room 1", "Hall A"
        [Required]
        [MaxLength(50)]
    public string? RoomNumber { get; set; }

        // auditorium size
        [Required]
        public int TotalRows { get; set; }

        [Required]
        public int SeatsPerRow { get; set; }

        public ICollection<Screening> Screenings { get; set; } = new List<Screening>();
    }
}