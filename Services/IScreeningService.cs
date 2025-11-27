using CinemaTicket.Models.DTOs;
using CinemaTicket.Models.Entities;

namespace CinemaTicket.Services
{
    public interface IScreeningService
    {
        // Sync
        IEnumerable<Screening> GetAll();
        Screening? GetById(int id);
        IEnumerable<Screening> GetByCinemaId(int cinemaId);

        // Async
        Task<IEnumerable<Screening>> GetAllAsync();
        Task<Screening?> GetByIdAsync(int id);
        Task<IEnumerable<Screening>> GetByCinemaIdAsync(int cinemaId);
        Task<IEnumerable<ScreeningDto>> GetUpcomingScreeningsAsync(DateTime? from = null, int? take = null);

        // CRUD (async)
        Task<Screening> CreateAsync(Screening screening);
        Task UpdateAsync(Screening screening);
        Task DeleteAsync(int id);
    }
}