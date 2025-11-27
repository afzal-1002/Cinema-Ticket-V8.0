using CinemaTicket.Data;
using CinemaTicket.Models.Entities;
using CinemaTicket.Models.DTOs;  // Changed from .Dto to .DTOs
using CinemaTicket.Services;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CinemaTicket.Services.Implementation
{
    public class ReservationService : IReservationService
    {
        private readonly ApplicationDbContext _context;

        public ReservationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public IEnumerable<string> GetOccupiedSeatCodes(int screeningId)
        {
            return _context.Reservations
                .Where(r => r.ScreeningId == screeningId)
                .Select(r => r.SeatNumber)
                .ToList();
        }

        public Dictionary<string, int> GetOccupiedSeatOwners(int screeningId)
        {
            return _context.Reservations
                .Where(r => r.ScreeningId == screeningId)
                .ToDictionary(r => r.SeatNumber, r => r.UserId);
        }

        public async Task<Reservation?> CreateReservationAsync(int userId, int screeningId, string seatNumber)
        {
            var existingReservation = await _context.Reservations
                .FirstOrDefaultAsync(r => r.ScreeningId == screeningId && r.SeatNumber == seatNumber);

            if (existingReservation != null)
            {
                throw new InvalidOperationException($"Seat {seatNumber} is already reserved.");
            }

            var reservation = new Reservation
            {
                UserId = userId,
                ScreeningId = screeningId,
                SeatNumber = seatNumber
            };

            _context.Reservations.Add(reservation);
            await _context.SaveChangesAsync();

            return reservation;
        }

        public async Task<bool> UpdateReservationAsync(Reservation reservation)
        {
            try
            {
                _context.Reservations.Update(reservation);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                var entry = ex.Entries.Single();
                var databaseValues = await entry.GetDatabaseValuesAsync();

                if (databaseValues == null)
                {
                    throw new InvalidOperationException(
                        "The reservation was deleted by another user.");
                }
                else
                {
                    var databaseReservation = (Reservation)databaseValues.ToObject();
                    throw new InvalidOperationException(
                        $"Concurrency conflict! Someone else modified this reservation.\n" +
                        $"Current seat: {databaseReservation.SeatNumber}");
                }
            }
        }

        public async Task<bool> DeleteReservationAsync(int id)
        {
            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation == null)
            {
                return false;
            }

            try
            {
                _context.Reservations.Remove(reservation);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new InvalidOperationException(
                    "The reservation was modified or deleted by another user.");
            }
        }

        public ReservationResultDto ReserveSeat(int screeningId, int row, int seat, int userId)
        {
            try
            {
                var screening = _context.Screenings
                    .Include(s => s.Cinema)
                    .FirstOrDefault(s => s.Id == screeningId);

                if (screening == null)
                    return ReservationResultDto.Fail("Screening not found.");

                int seatsPerRow = screening.Cinema?.SeatsPerRow ?? 0;
                if (seatsPerRow <= 0)
                    return ReservationResultDto.Fail("Invalid cinema seat configuration.");

                int seatNumber = (row - 1) * seatsPerRow + seat;
                string seatCode = seatNumber.ToString();

                bool alreadyReserved = _context.Reservations
                    .Any(r => r.ScreeningId == screeningId && r.SeatNumber == seatCode);

                if (alreadyReserved)
                    return ReservationResultDto.Fail("Seat already reserved.");

                var reservation = new Reservation
                {
                    ScreeningId = screeningId,
                    SeatNumber = seatCode,
                    UserId = userId
                };

                _context.Reservations.Add(reservation);
                _context.SaveChanges();

                return ReservationResultDto.Ok();
            }
            catch (Exception ex)
            {
                return ReservationResultDto.Fail(ex.Message);
            }
        }

        public ReservationResultDto ReleaseSeat(int screeningId, int row, int seat, int userId, bool isAdmin)
        {
            try
            {
                var screening = _context.Screenings
                    .Include(s => s.Cinema)
                    .FirstOrDefault(s => s.Id == screeningId);

                if (screening == null)
                    return ReservationResultDto.Fail("Screening not found.");

                int seatsPerRow = screening.Cinema?.SeatsPerRow ?? 0;
                if (seatsPerRow <= 0)
                    return ReservationResultDto.Fail("Invalid cinema seat configuration.");

                int seatNumber = (row - 1) * seatsPerRow + seat;
                string seatCode = seatNumber.ToString();

                var reservation = _context.Reservations
                    .FirstOrDefault(r => r.ScreeningId == screeningId && r.SeatNumber == seatCode);

                if (reservation == null)
                    return ReservationResultDto.Fail("Seat is not reserved.");

                if (!isAdmin && reservation.UserId != userId)
                    return ReservationResultDto.Fail("You are not allowed to cancel this reservation.");

                _context.Reservations.Remove(reservation);
                _context.SaveChanges();

                return ReservationResultDto.Ok();
            }
            catch (Exception ex)
            {
                return ReservationResultDto.Fail(ex.Message);
            }
        }
    }
}
