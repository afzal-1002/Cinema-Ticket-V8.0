using System.Collections.Generic;
using System.Threading.Tasks;
using CinemaTicket.Models.Entities;

namespace CinemaTicket.Services
{
    public interface IMovieService
    {
        Task<IEnumerable<string>> GetAllMovieTitlesAsync();
        Task<IEnumerable<Screening>> GetScreeningsByTitleAsync(string title);
        Task<Screening?> GetScreeningByIdAsync(int id);
    }
}
