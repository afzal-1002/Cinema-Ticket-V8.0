using System;
using System.ComponentModel.DataAnnotations;

namespace CinemaTicket.Models.Entities
{
    public class Screening
    {
        public int Id { get; set; }

        [Required]
        public int CinemaId { get; set; }

        [Required]
        [MaxLength(200)]
        public string MovieTitle { get; set; } = string.Empty;

        [Required]
        public DateTime StartTime { get; set; }

        [Required]
        public DateTime EndTime { get; set; }

        // Optimistic concurrency control (matches DB TIMESTAMP column)
        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        // Navigation property
        public Cinema? Cinema { get; set; }

        // ❌ REMOVED - these columns don't exist in init.sql:
        // public int Rows { get; set; }
        // public int SeatsPerRow { get; set; }
    }
}