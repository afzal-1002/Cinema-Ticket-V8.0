using System.Collections.Generic;
using System.Threading.Tasks;
using CinemaTicket.Models.Entities;

namespace CinemaTicket.Services
{
    public interface ICinemaService
    {
        Task<IEnumerable<Cinema>> GetAllAsync();
        Task<Cinema?> GetByIdAsync(int id);
    // Return a Cinema DTO (includes screenings and reservation counts)
    Task<CinemaTicket.Models.Dto.CinemaDto?> GetCinemaDtoByIdAsync(int id);
    Task<IEnumerable<Screening>> GetUpcomingScreeningsAsync(int cinemaId);

    // Get distinct movie titles shown in a hall (matches by hall name fragment)
    Task<IEnumerable<CinemaTicket.Models.Dto.MovieDto>> GetMoviesByHallNameAsync(string hallName);

    // Get distinct movie titles with screenings in the next N days
    Task<IEnumerable<CinemaTicket.Models.Dto.MovieDto>> GetMoviesComingInDaysAsync(int days);

    // Get distinct movie titles for the current day
    Task<IEnumerable<CinemaTicket.Models.Dto.MovieDto>> GetMoviesForCurrentDayAsync();

    // Search screenings by movie title keyword limited to next N days (returns DTOs)
    Task<IEnumerable<CinemaTicket.Models.Dto.ScreeningDto>> SearchScreeningsByKeywordAsync(string keyword, int days = 7);

    // admin operations
        Task<Cinema> CreateAsync(Cinema model);
        Task UpdateAsync(Cinema model);
        Task DeleteAsync(int id);
    }
}
