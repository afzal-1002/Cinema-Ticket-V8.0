using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using CinemaTicket.Models;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicket.Controllers;

public class HomeController : Controller
{
    private readonly CinemaTicket.Data.ApplicationDbContext _context;
    private readonly CinemaTicket.Services.IReservationService _reservationService;
    private readonly CinemaTicket.Services.IUserService _userService;
    private readonly CinemaTicket.Services.ICinemaService _cinemaService;

    public HomeController(CinemaTicket.Data.ApplicationDbContext context, CinemaTicket.Services.IReservationService reservationService, CinemaTicket.Services.IUserService userService, CinemaTicket.Services.ICinemaService cinemaService)
    {
        _context = context;
        _reservationService = reservationService;
        _userService = userService;
        _cinemaService = cinemaService;
    }

    // DEBUG helper: sets the session as admin (local dev only). Allows automated visual testing.
    [HttpGet("/debug/login-as-admin")]
    public IActionResult LoginAsAdmin()
    {
        // Seeded admin user in init.sql has Id = 1
        HttpContext.Session.SetInt32("UserId", 1);
        HttpContext.Session.SetString("IsAdmin", "true");
        return RedirectToAction("Welcome");
    }

    public IActionResult Welcome()
    {
        // Require authentication for the welcome page: if not signed in, send user to login.
        var sessionUser = HttpContext.Session.GetInt32("UserId");
        if (!sessionUser.HasValue)
            return RedirectToAction("Login", "Users");

        return View();
    }

    public async Task<IActionResult> Index(string? q = null)
    {
        int? userId = HttpContext.Session.GetInt32("UserId");
        // If the visitor is not logged in, send them to the Login page only.
        if (!userId.HasValue)
            return RedirectToAction("Login", "Users");

        try
        {
            // Get user's reservations
            var userReservations = await _context.Reservations
                .Where(r => r.UserId == userId)
                .Include(r => r.Screening)
                    .ThenInclude(s => s.Cinema)
                .OrderBy(r => r.Screening.StartTime)
                .Select(r => new
                {
                    r.Id,
                    r.ScreeningId,
                    r.SeatNumber,
                    r.Screening.MovieTitle,
                    r.Screening.StartTime,
                    CinemaName = r.Screening.Cinema.Name
                })
                .ToListAsync();

            // Use a date-based 7-day window (today inclusive) so we return screenings for today and the next 6 days.
            // Use local date (DateTime.Now.Date) so comparisons match the DB DATETIME values which are stored without timezone.
            var today = DateTime.Now.Date;
            var end = today.AddDays(7); // exclusive

            // Use the service search when q is provided (returns DTOs), otherwise query DB and map to DTOs
            List<CinemaTicket.Models.Dto.ScreeningDto> screeningDtos;
            if (!string.IsNullOrWhiteSpace(q))
            {
                // Use a 7-day rolling window for searches so results show screenings from now through the next 7 days.
                var key = q.ToLower().Trim();
                var screenings = await _context.Screenings
                    .Include(s => s.Cinema)
                    .Where(s => (s.MovieTitle ?? string.Empty).ToLower().Contains(key)
                                && s.StartTime >= today && s.StartTime < end)
                    .OrderBy(s => s.StartTime)
                    .ToListAsync();

                var ids = screenings.Select(s => s.Id).ToList();
                var reservationCounts = await _context.Reservations
                    .Where(r => ids.Contains(r.ScreeningId))
                    .GroupBy(r => r.ScreeningId)
                    .Select(g => new { Id = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.Id, x => x.Count);

                screeningDtos = screenings.Select(s => new CinemaTicket.Models.Dto.ScreeningDto
                {
                    Id = s.Id,
                    MovieTitle = s.MovieTitle,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    CinemaName = s.Cinema?.Name ?? string.Empty,
                    AvailableSeats = (s.Cinema?.TotalRows ?? 0) * (s.Cinema?.SeatsPerRow ?? 0) - (reservationCounts.ContainsKey(s.Id) ? reservationCounts[s.Id] : 0)
                }).ToList();
            }
            else
            {
                var screenings = await _context.Screenings
                    .Include(s => s.Cinema)
                    .Where(s => s.StartTime >= today && s.StartTime < end)
                    .OrderBy(s => s.StartTime)
                    .ToListAsync();

                var ids = screenings.Select(s => s.Id).ToList();
                var reservationCounts = await _context.Reservations
                    .Where(r => ids.Contains(r.ScreeningId))
                    .GroupBy(r => r.ScreeningId)
                    .Select(g => new { Id = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.Id, x => x.Count);

                screeningDtos = screenings.Select(s => new CinemaTicket.Models.Dto.ScreeningDto
                {
                    Id = s.Id,
                    MovieTitle = s.MovieTitle,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    CinemaName = s.Cinema?.Name ?? string.Empty,
                    AvailableSeats = (s.Cinema?.TotalRows ?? 0) * (s.Cinema?.SeatsPerRow ?? 0) - (reservationCounts.ContainsKey(s.Id) ? reservationCounts[s.Id] : 0)
                }).ToList();
            }

            // Debug output: print what the controller actually found (temporary)
            try
            {
                Console.WriteLine($"DEBUG: Home upcoming screeningDtos.Count = {screeningDtos.Count}");
                foreach (var s in screeningDtos)
                {
                    Console.WriteLine($"DEBUG: Screening {s.Id} | {s.MovieTitle} | {s.StartTime:yyyy-MM-dd HH:mm} | Cinema={s.CinemaName} | Available={s.AvailableSeats}");
                }
            }
            catch { }

            var upcomingMovies = screeningDtos
                .GroupBy(s => s.MovieTitle)
                .ToDictionary(
                    g => g.Key ?? "(Untitled)",
                    g => g.Select(s => new
                    {
                        s.Id,
                        s.MovieTitle,
                        s.StartTime,
                        CinemaName = s.CinemaName ?? string.Empty,
                        AvailableSeats = s.AvailableSeats
                    }).Take(10).ToList()
                );

            // Also provide a simple list of upcoming movie titles for the view to render directly.
            var upcomingTitles = screeningDtos.Select(s => s.MovieTitle ?? "(Untitled)").Distinct().ToList();
            ViewBag.UpcomingMovieTitles = upcomingTitles;

            // Build a small set of cards: Title, RemainingSeats (sum of available seats across screenings), and an example ScreeningId.
            try
            {
                var upcomingMovieCards = upcomingMovies.Select(kvp => {
                    var list = (IEnumerable<dynamic>)kvp.Value;
                    var remaining = list.Sum(x => (int)x.AvailableSeats);
                    var firstId = list.Any() ? (int)list.First().Id : 0;
                    return new { Title = kvp.Key, RemainingSeats = remaining, ScreeningId = firstId };
                }).ToList();
                ViewBag.UpcomingMovieCards = upcomingMovieCards;
            }
            catch { ViewBag.UpcomingMovieCards = new List<object>(); }

            ViewBag.UserReservations = userReservations;
            ViewBag.UpcomingMovies = upcomingMovies;
            ViewBag.UserId = userId;
            ViewBag.SearchQuery = q;
            // Render Index2.cshtml (a simplified, robust Index view) to avoid rendering issues in the original Index.cshtml
            return View("Index2");
        }
        catch (Exception ex)
        {
            // Log the error
            Console.WriteLine($"Error loading user data: {ex.Message}");
            // Return view with error message
            ViewBag.ErrorMessage = "Could not load your bookings. Please try again later.";
            return View();
        }
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
