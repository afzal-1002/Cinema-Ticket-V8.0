using CinemaTicket.Data;
using CinemaTicket.Models.Entities;
using CinemaTicket.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicket.Controllers
{
    public class ReservationManualTestController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IReservationService _reservationService;

        public ReservationManualTestController(ApplicationDbContext context, IReservationService reservationService)
        {
            _context = context;
            _reservationService = reservationService;
        }

        public async Task<IActionResult> Edit(int id)
        {
            var reservation = await _context.Reservations
                .Include(r => r.User)
                .Include(r => r.Screening)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reservation == null) return NotFound();

            ViewBag.OriginalRowVersion = reservation.RowVersion;
            return View(reservation);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, string seatNumber, DateTime originalRowVersion)
        {
            try
            {
                var reservation = await _context.Reservations.FindAsync(id);
                if (reservation == null) return NotFound();

                // Simulate user reading old data
                reservation.RowVersion = originalRowVersion;
                reservation.SeatNumber = seatNumber;

                var success = await _reservationService.UpdateReservationAsync(reservation);
                
                TempData["SuccessMessage"] = $"✓ Update successful! New RowVersion: {reservation.RowVersion:yyyy-MM-dd HH:mm:ss}";
                return RedirectToAction("Edit", new { id });
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = $"❌ Concurrency Error: {ex.Message}";
                return RedirectToAction("Edit", new { id });
            }
        }
    }
}