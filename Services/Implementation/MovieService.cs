using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CinemaTicket.Data;
using CinemaTicket.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicket.Services.Implementation
{
    public class MovieService : IMovieService
    {
        private readonly ApplicationDbContext _db;

        public MovieService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IEnumerable<string>> GetAllMovieTitlesAsync()
        {
            var now = DateTime.Now;
            return await _db.Screenings
                .AsNoTracking()
                .Where(s => s.StartTime > now)
                .Select(s => s.MovieTitle)
                .Distinct()
                .OrderBy(t => t)
                .ToListAsync();
        }

        public async Task<IEnumerable<Screening>> GetScreeningsByTitleAsync(string title)
        {
            var now = DateTime.Now;
            return await _db.Screenings
                .AsNoTracking()
                .Include(s => s.Cinema)
                .Where(s => s.MovieTitle == title && s.StartTime > now)
                .OrderBy(s => s.StartTime)
                .ToListAsync();
        }

        public async Task<Screening?> GetScreeningByIdAsync(int id)
        {
            return await _db.Screenings
                .AsNoTracking()
                .Include(s => s.Cinema)
                .FirstOrDefaultAsync(s => s.Id == id);
        }
    }
}
