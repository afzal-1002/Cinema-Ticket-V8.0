using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using CinemaTicket.Models;
using Microsoft.EntityFrameworkCore;
using CinemaTicket.Models.DTOs;
using CinemaTicket.Services;
using Microsoft.AspNetCore.Http;

namespace CinemaTicket.Controllers;

public class HomeController : Controller
{
    private readonly CinemaTicket.Data.ApplicationDbContext _context;
    private readonly CinemaTicket.Services.IReservationService _reservationService;
    private readonly CinemaTicket.Services.IUserService _userService;
    private readonly CinemaTicket.Services.ICinemaService _cinemaService;

    public HomeController(
        CinemaTicket.Data.ApplicationDbContext context,
        CinemaTicket.Services.IReservationService reservationService,
        CinemaTicket.Services.IUserService userService,
        CinemaTicket.Services.ICinemaService cinemaService)
    {
        _context = context;
        _reservationService = reservationService;
        _userService = userService;
        _cinemaService = cinemaService;
    }

    // DEBUG helper
    [HttpGet("/debug/login-as-admin")]
    public IActionResult LoginAsAdmin()
    {
        HttpContext.Session.SetInt32("UserId", 1);
        HttpContext.Session.SetString("IsAdmin", "true");
        return RedirectToAction("Welcome");
    }

    public IActionResult Welcome()
    {
        var sessionUser = HttpContext.Session.GetInt32("UserId");
        if (!sessionUser.HasValue)
            return RedirectToAction("Login", "Users");

        return View();
    }

    public async Task<IActionResult> Index(string? q = null)
    {
        int? userId = HttpContext.Session.GetInt32("UserId");
        if (!userId.HasValue)
            return RedirectToAction("Login", "Users");

        try
        {
            // User reservations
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

            var today = DateTime.Now.Date;
            var end = today.AddDays(7);

            List<ScreeningDto> screeningDtos;

            if (!string.IsNullOrWhiteSpace(q))
            {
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

                screeningDtos = screenings.Select(s => new ScreeningDto
                {
                    Id = s.Id,
                    MovieTitle = s.MovieTitle,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    CinemaName = s.Cinema?.Name ?? string.Empty,
                    AvailableSeats = (s.Cinema?.TotalRows ?? 0) * (s.Cinema?.SeatsPerRow ?? 0)
                                     - (reservationCounts.ContainsKey(s.Id) ? reservationCounts[s.Id] : 0)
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

                screeningDtos = screenings.Select(s => new ScreeningDto
                {
                    Id = s.Id,
                    MovieTitle = s.MovieTitle,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    CinemaName = s.Cinema?.Name ?? string.Empty,
                    AvailableSeats = (s.Cinema?.TotalRows ?? 0) * (s.Cinema?.SeatsPerRow ?? 0)
                                     - (reservationCounts.ContainsKey(s.Id) ? reservationCounts[s.Id] : 0)
                }).ToList();
            }

            // Debug print
            try
            {
                Console.WriteLine($"DEBUG: screeningDtos.Count = {screeningDtos.Count}");
                foreach (var s in screeningDtos)
                {
                    Console.WriteLine($"DEBUG: {s.Id} | {s.MovieTitle} | {s.StartTime} | Cinema={s.CinemaName} | Avail={s.AvailableSeats}");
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

            ViewBag.UpcomingMovieTitles = screeningDtos
                .Select(s => s.MovieTitle ?? "(Untitled)")
                .Distinct()
                .ToList();

            try
            {
                var upcomingMovieCards = upcomingMovies.Select(kvp =>
                {
                    var list = (IEnumerable<dynamic>)kvp.Value;
                    var remaining = list.Sum(x => (int)x.AvailableSeats);
                    var firstId = list.Any() ? (int)list.First().Id : 0;
                    return new { Title = kvp.Key, RemainingSeats = remaining, ScreeningId = firstId };
                }).ToList();
                ViewBag.UpcomingMovieCards = upcomingMovieCards;
            }
            catch
            {
                ViewBag.UpcomingMovieCards = new List<object>();
            }

            ViewBag.UserReservations = userReservations;
            ViewBag.UpcomingMovies = upcomingMovies;
            ViewBag.UserId = userId;
            ViewBag.SearchQuery = q;

            return View("Index2");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading user data: {ex.Message}");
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
