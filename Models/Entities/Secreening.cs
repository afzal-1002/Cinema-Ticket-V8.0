using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CinemaTicket.Models.Entities
{
    using Microsoft.AspNetCore.Mvc.ModelBinding;

    public class Screening : IValidatableObject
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
    [BindRequired]
    [Display(Name = "Start Time")]
    [DataType(DataType.DateTime)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm}", ApplyFormatInEditMode = true)]
    public DateTime StartTime { get; set; }

    [Required]
    [BindRequired]
    [Display(Name = "End Time")]
    [DataType(DataType.DateTime)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm}", ApplyFormatInEditMode = true)]
    public DateTime EndTime { get; set; }

        // ONE SCREENING → MANY RESERVATIONS
        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

        public int Rows => Cinema?.TotalRows ?? 0;
        public int SeatsPerRow => Cinema?.SeatsPerRow ?? 0;

        // Model-level validation to prevent saving default/invalid dates
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (StartTime == default(DateTime))
            {
                yield return new ValidationResult("Start time is required.", new[] { nameof(StartTime) });
            }

            if (EndTime == default(DateTime))
            {
                yield return new ValidationResult("End time is required.", new[] { nameof(EndTime) });
            }

            if (EndTime != default(DateTime) && StartTime != default(DateTime) && EndTime <= StartTime)
            {
                yield return new ValidationResult("End time must be after start time.", new[] { nameof(EndTime), nameof(StartTime) });
            }
        }
    }
}