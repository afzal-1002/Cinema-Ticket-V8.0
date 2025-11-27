
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CinemaTicket.Models.Entities;
using CinemaTicket.Models.DTOs;

namespace CinemaTicket.Services
{
    public interface IReservationService
    {
        IEnumerable<string> GetOccupiedSeatCodes(int screeningId);
        Dictionary<string, int> GetOccupiedSeatOwners(int screeningId);

        Task<Reservation?> CreateReservationAsync(int userId, int screeningId, string seatNumber);
        Task<bool> UpdateReservationAsync(Reservation reservation);
        Task<bool> DeleteReservationAsync(int id);

        // Updated to use DTO
        ReservationResultDto ReserveSeat(int screeningId, int row, int seat, int userId);
        ReservationResultDto ReleaseSeat(int screeningId, int row, int seat, int userId, bool isAdmin);
    }
}
