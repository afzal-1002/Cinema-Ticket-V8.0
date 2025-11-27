using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CinemaTicket.Models.Entities
{
    public class Cinema
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string RoomNumber { get; set; } = string.Empty;

        [Required]
        [Range(1, 50)]
        public int TotalRows { get; set; }

        [Required]
        [Range(1, 50)]
        public int SeatsPerRow { get; set; }

        // Optimistic concurrency control (matches DB TIMESTAMP column)
        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        // Navigation property: One Cinema has many Screenings
        public ICollection<Screening> Screenings { get; set; } = new List<Screening>();
    }
}