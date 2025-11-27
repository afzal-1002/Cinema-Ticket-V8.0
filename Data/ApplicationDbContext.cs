using CinemaTicket.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicket.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Cinema> Cinemas { get; set; } = null!;
        public DbSet<Screening> Screenings { get; set; } = null!;
        public DbSet<Reservation> Reservations { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Timestamp concurrency tokens
            modelBuilder.Entity<User>()
                .Property(u => u.RowVersion)
                .IsRowVersion();

            modelBuilder.Entity<Cinema>()
                .Property(c => c.RowVersion)
                .IsRowVersion();

            modelBuilder.Entity<Screening>()
                .Property(s => s.RowVersion)
                .IsRowVersion();

            modelBuilder.Entity<Reservation>()
                .Property(r => r.RowVersion)
                .IsRowVersion();

            // Configure relationships
            modelBuilder.Entity<Screening>()
                .HasOne(s => s.Cinema)
                .WithMany(c => c.Screenings)  // ✅ Cinema.Screenings navigation property
                .HasForeignKey(s => s.CinemaId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Reservation>()
                .HasIndex(r => new { r.ScreeningId, r.SeatNumber })
                .IsUnique();
        }
    }
}
