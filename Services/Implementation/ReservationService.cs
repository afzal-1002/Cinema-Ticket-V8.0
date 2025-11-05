using CinemaTicket.Data;
using CinemaTicket.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System;

namespace CinemaTicket.Services.Implementation
{
    public class ReservationService : CinemaTicket.Services.IReservationService
    {
        private readonly ApplicationDbContext _context;

        public ReservationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public IEnumerable<string> GetOccupiedSeatCodes(int screeningId)
        {
            return _context.Reservations
                .Where(r => r.ScreeningId == screeningId && r.SeatNumber != null)
                .Select(r => r.SeatNumber!)
                .ToList();
        }

        // Returns a dictionary mapping occupied seat code -> reservation owner userId
        public Dictionary<string,int> GetOccupiedSeatOwners(int screeningId)
        {
            return _context.Reservations
                .Where(r => r.ScreeningId == screeningId && r.SeatNumber != null)
                .Select(r => new { r.SeatNumber, r.UserId })
                .ToDictionary(x => x.SeatNumber!, x => x.UserId);
        }

        private string SeatCode(int row, int seat)
        {
            if (row < 1) row = 1;
            return $"{(char)('A' + row - 1)}{seat}";
        }

        public (bool Success, string Error) ReserveSeat(int screeningId, int row, int seat, int userId)
        {
            var code = SeatCode(row, seat);
            // Check screening exists
            var screening = _context.Screenings.Include(s => s.Cinema).FirstOrDefault(s => s.Id == screeningId);
            if (screening == null) return (false, "Screening not found");

            // Validate row/seat
            if (row < 1 || row > screening.Rows || seat < 1 || seat > screening.SeatsPerRow)
                return (false, "Invalid seat coordinates");

            // Check if occupied
            if (_context.Reservations.Any(r => r.ScreeningId == screeningId && r.SeatNumber == code))
                return (false, "Seat already reserved");

            var reservation = new Reservation
            {
                ScreeningId = screeningId,
                UserId = userId,
                SeatNumber = code
            };
            _context.Reservations.Add(reservation);
            try
            {
                _context.SaveChanges();
                return (true, string.Empty);
            }
            catch (DbUpdateException)
            {
                // likely unique constraint violation - seat taken concurrently
                return (false, "Seat already reserved");
            }
        }

        public (bool Success, string Error) ReleaseSeat(int screeningId, int row, int seat, int userId, bool isAdmin)
        {
            var code = SeatCode(row, seat);
            var reservation = _context.Reservations.FirstOrDefault(r => r.ScreeningId == screeningId && r.SeatNumber == code);
            if (reservation == null) return (false, "Reservation not found");
            // allow owner or admin
            if (reservation.UserId != userId && !isAdmin)
                return (false, "Only reservation owner or admin can release the seat");

            _context.Reservations.Remove(reservation);
            _context.SaveChanges();
            return (true, string.Empty);
        }
    }
}
