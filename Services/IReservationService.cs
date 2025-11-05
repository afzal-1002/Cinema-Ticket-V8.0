using System.Collections.Generic;

namespace CinemaTicket.Services
{
    public interface IReservationService
    {
        IEnumerable<string> GetOccupiedSeatCodes(int screeningId);
        Dictionary<string,int> GetOccupiedSeatOwners(int screeningId);
        (bool Success, string Error) ReserveSeat(int screeningId, int row, int seat, int userId);
        // ReleaseSeat now accepts isAdmin so administrators can release any reservation
        (bool Success, string Error) ReleaseSeat(int screeningId, int row, int seat, int userId, bool isAdmin);
    }
}
