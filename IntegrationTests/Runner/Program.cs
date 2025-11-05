using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicket.IntegrationRunner
{
    // Minimal local entity definitions and DbContext to avoid depending on the main project during the run.
    public class Cinema
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? RoomNumber { get; set; }
        public int TotalRows { get; set; }
        public int SeatsPerRow { get; set; }
    }

    public class Screening
    {
        public int Id { get; set; }
        public int CinemaId { get; set; }
        public string? MovieTitle { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
    }

    public class User
    {
        public int Id { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
    }

    public class Reservation
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int ScreeningId { get; set; }
        public string? SeatNumber { get; set; }
    }

    public class TestDbContext : DbContext
    {
        public TestDbContext(DbContextOptions<TestDbContext> options) : base(options) { }

        public DbSet<Cinema> Cinemas { get; set; } = null!;
        public DbSet<Screening> Screenings { get; set; } = null!;
        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Reservation> Reservations { get; set; } = null!;
    }

    internal class Program
    {
        private static string ConnectionString = "server=127.0.0.1;port=3307;database=cinema_db;user=cinema_user;password=cinema_pass";

        static int Main(string[] args)
        {
            Console.WriteLine("Integration runner started...");

            try
            {
                RunUniqueIndexTest();
                RunCascadeDeleteTest();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR: {ex}");
                return 2;
            }

            Console.WriteLine("All integration checks passed.");
            return 0;
        }

        private static TestDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<TestDbContext>()
                .UseMySql(ConnectionString, ServerVersion.AutoDetect(ConnectionString))
                .Options;

            return new TestDbContext(options);
        }

        private static void RunUniqueIndexTest()
        {
            Console.WriteLine("Running unique-index test...");
            using var ctx = CreateContext();

            var name = "IR_TestCinema_" + Guid.NewGuid().ToString("N");
            var c1 = new Cinema { Name = name, RoomNumber = "R1", TotalRows = 2, SeatsPerRow = 2 };
            var c2 = new Cinema { Name = name, RoomNumber = "R2", TotalRows = 1, SeatsPerRow = 1 };

            try
            {
                var existing = ctx.Cinemas.FirstOrDefault(c => c.Name == name);
                if (existing != null) { ctx.Cinemas.Remove(existing); ctx.SaveChanges(); }

                ctx.Cinemas.Add(c1);
                ctx.SaveChanges();

                ctx.Cinemas.Add(c2);
                try
                {
                    ctx.SaveChanges();
                    throw new Exception("Unique index test failed: duplicate insert succeeded.");
                }
                catch (DbUpdateException)
                {
                    Console.WriteLine("Unique index enforced (DbUpdateException thrown as expected).");
                }
            }
            finally
            {
                var created = ctx.Cinemas.FirstOrDefault(c => c.Name == name);
                if (created != null) { ctx.Cinemas.Remove(created); ctx.SaveChanges(); }
            }
        }

        private static void RunCascadeDeleteTest()
        {
            Console.WriteLine("Running cascade-delete test...");
            using var ctx = CreateContext();

            var cinemaName = "IR_CascadeCinema_" + Guid.NewGuid().ToString("N");
            var cinema = new Cinema { Name = cinemaName, RoomNumber = "CR", TotalRows = 2, SeatsPerRow = 2 };
            ctx.Cinemas.Add(cinema);
            ctx.SaveChanges();

            var screening = new Screening
            {
                CinemaId = cinema.Id,
                MovieTitle = "IR Movie",
                StartTime = DateTime.UtcNow.AddHours(1),
                EndTime = DateTime.UtcNow.AddHours(2)
            };
            ctx.Screenings.Add(screening);
            ctx.SaveChanges();

            var user = new User {
                Email = "ir_user_" + Guid.NewGuid().ToString("N") + "@test",
                Password = "x",
                Username = "ir_user",
                FirstName = "IR",
                LastName = "Runner",
                PhoneNumber = "0000000000"
            };
            ctx.Users.Add(user);
            ctx.SaveChanges();

            var reservation = new Reservation { ScreeningId = screening.Id, UserId = user.Id, SeatNumber = "A1" };
            ctx.Reservations.Add(reservation);
            ctx.SaveChanges();

            // Delete cinema
            ctx.Cinemas.Remove(cinema);
            ctx.SaveChanges();

            var dbScreening = ctx.Screenings.FirstOrDefault(s => s.Id == screening.Id);
            var dbReservation = ctx.Reservations.FirstOrDefault(r => r.Id == reservation.Id);

            if (dbScreening != null) throw new Exception("Cascade test failed: screening still exists after cinema delete.");
            if (dbReservation != null) throw new Exception("Cascade test failed: reservation still exists after cinema delete.");

            // cleanup user
            var dbUser = ctx.Users.FirstOrDefault(u => u.Id == user.Id);
            if (dbUser != null) { ctx.Users.Remove(dbUser); ctx.SaveChanges(); }

            Console.WriteLine("Cascade-delete test passed.");
        }
    }
}
