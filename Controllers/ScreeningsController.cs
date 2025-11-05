using Microsoft.AspNetCore.Mvc;
using CinemaTicket.Services;
using CinemaTicket.Data;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using CinemaTicket.Models.Entities;
using System;

namespace CinemaTicket.Controllers
{
    public class ScreeningsController : BaseController
    {
        private readonly ApplicationDbContext _context;
        private readonly IReservationService _reservationService;

        public ScreeningsController(ApplicationDbContext context, IReservationService reservationService)
        {
            _context = context;
            _reservationService = reservationService;
        }

        // GET: /Screenings
        public IActionResult Index(string? q)
        {
            // Show screenings that are upcoming (date-based: today and next 6 days)
            // Use local date so comparisons match DB DATETIME values (no timezone information stored)
            var today = DateTime.Now.Date;
            var endDate = today.AddDays(7); // exclusive
            var query = _context.Screenings
                .Include(s => s.Cinema)
                .Where(s => s.StartTime >= today && s.StartTime < endDate);

            if (!string.IsNullOrWhiteSpace(q))
            {
                var key = q.ToLower().Trim();
                query = query.Where(s => (s.MovieTitle ?? string.Empty).ToLower().Contains(key));
            }

            var screenings = query.OrderBy(s => s.StartTime).ToList();

            // compute booked seats per screening to display totals in the index view
            var bookedCounts = _context.Reservations
                .GroupBy(r => r.ScreeningId)
                .Select(g => new { ScreeningId = g.Key, Count = g.Count() })
                .ToDictionary(x => x.ScreeningId, x => x.Count);

            // Keep fully-booked screenings in the list but we'll mark them as 'Sold out' in the view.

            ViewBag.BookedCounts = bookedCounts;

            return View("Screening-Index", screenings);
        }

        // GET: /Screenings/Create
        [HttpGet]
        public IActionResult Create(int? cinemaId)
        {
            // only admins may create screenings
            var isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";
            if (!isAdmin) return Forbid();

            ViewBag.Cinemas = _context.Cinemas.ToList();
            var model = new Screening();
            if (cinemaId.HasValue)
            {
                model.CinemaId = cinemaId.Value;
            }
            return View("Screening-Create", model);
        }

        // POST: /Screenings/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Screening model)
        {
            // only admins may create screenings
            var isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";
            if (!isAdmin) return Forbid();

            // Server-side validation: ensure StartTime/EndTime are provided and sensible
            if (!ModelState.IsValid)
            {
                ViewBag.Cinemas = _context.Cinemas.ToList();
                return View("Screening-Create", model);
            }

            if (model.StartTime == default || model.EndTime == default)
            {
                ModelState.AddModelError(string.Empty, "Start time and end time are required and must be valid date/time values.");
                ViewBag.Cinemas = _context.Cinemas.ToList();
                return View("Screening-Create", model);
            }

            if (model.EndTime <= model.StartTime)
            {
                ModelState.AddModelError(string.Empty, "End time must be after start time.");
                ViewBag.Cinemas = _context.Cinemas.ToList();
                return View("Screening-Create", model);
            }

            try
            {
                _context.Screenings.Add(model);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                ViewBag.Cinemas = _context.Cinemas.ToList();
                return View("Screening-Create", model);
            }
        }

        // POST: /Screenings/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            // only admins may delete screenings
            var isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";
            if (!isAdmin) return Forbid();

            var screening = _context.Screenings.Include(sc => sc.Cinema).FirstOrDefault(sc => sc.Id == id);
            if (screening == null) return NotFound();

            // delete reservations for this screening
            var reservations = _context.Reservations.Where(r => r.ScreeningId == id);
            _context.Reservations.RemoveRange(reservations);
            _context.Screenings.Remove(screening);
            _context.SaveChanges();
            return RedirectToAction("Index");
        }

        // GET: /Screenings/Details/5
        public IActionResult Details(int id)
        {
            var screening = _context.Screenings.Include(s => s.Cinema).FirstOrDefault(s => s.Id == id);
            if (screening == null) return NotFound();

            // get occupied seats and their owners
            var occupiedOwners = _reservationService.GetOccupiedSeatOwners(id);
            var occupiedSet = occupiedOwners.Keys.ToHashSet();

            ViewBag.Occupied = occupiedSet;
            ViewBag.OccupiedOwners = occupiedOwners;
            ViewBag.CurrentUserId = HttpContext.Session.GetInt32("UserId");
            ViewBag.IsAdmin = HttpContext.Session.GetString("IsAdmin") == "true";
            return View("Screening-Details", screening);
        }

        // POST: /Screenings/Reserve
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Reserve(int screeningId, int row, int seat)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Users");

            var result = _reservationService.ReserveSeat(screeningId, row, seat, userId.Value);
            if (!result.Success)
            {
                TempData["Error"] = result.Error;
            }
            return RedirectToAction("Details", new { id = screeningId });
        }

        // POST: /Screenings/Release
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Release(int screeningId, int row, int seat)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Users");

            var isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";

            var result = _reservationService.ReleaseSeat(screeningId, row, seat, userId.Value, isAdmin);
            if (!result.Success)
            {
                TempData["Error"] = result.Error;
            }
            else
            {
                TempData["Success"] = "Reservation canceled successfully. You can now book other seats.";
            }
            return RedirectToAction("Details", new { id = screeningId });
        }

        // POST: /Screenings/ReserveMultiple
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ReserveMultiple(int screeningId, List<string> seats)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Users");

            if (seats == null || seats.Count == 0)
            {
                TempData["Error"] = "No seats selected";
                return RedirectToAction("Details", new { id = screeningId });
            }

            var errors = new List<string>();
            var successCount = 0;

            foreach (var seatCode in seats)
            {
                // Parse seat code (e.g., "A5" -> row=1, seat=5)
                if (seatCode.Length < 2) continue;
                
                char rowChar = seatCode[0];
                int row = rowChar - 'A' + 1;
                if (!int.TryParse(seatCode.Substring(1), out int seat)) continue;

                var result = _reservationService.ReserveSeat(screeningId, row, seat, userId.Value);
                if (result.Success)
                {
                    successCount++;
                }
                else
                {
                    errors.Add($"Seat {seatCode}: {result.Error}");
                }
            }

            if (successCount > 0)
            {
                TempData["Success"] = $"Successfully reserved {successCount} seat(s)";
            }
            
            if (errors.Count > 0)
            {
                TempData["Error"] = string.Join("; ", errors);
            }

            return RedirectToAction("Details", new { id = screeningId });
        }
    }
}
