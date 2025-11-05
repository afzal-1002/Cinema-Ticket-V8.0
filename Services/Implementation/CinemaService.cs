using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CinemaTicket.Data;
using CinemaTicket.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicket.Services.Implementation
{
    public class CinemaService : ICinemaService
    {
        private readonly ApplicationDbContext _db;

        public CinemaService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IEnumerable<Cinema>> GetAllAsync()
        {
            return await _db.Cinemas
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        public async Task<Cinema?> GetByIdAsync(int id)
        {
            return await _db.Cinemas
                .AsNoTracking()
                .Include(c => c.Screenings)
                    .ThenInclude(s => s.Reservations)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<CinemaTicket.Models.Dto.CinemaDto?> GetCinemaDtoByIdAsync(int id)
        {
            // Load the cinema and its screenings + reservations. Avoid including the back-reference
            // (Screening -> Cinema) which would create a cycle for a no-tracking query.
            var cinema = await _db.Cinemas
                .AsNoTracking()
                .Include(c => c.Screenings)
                    .ThenInclude(s => s.Reservations)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cinema == null) return null;

            var screeningDtos = new List<CinemaTicket.Models.Dto.ScreeningDto>();
            foreach (var s in cinema.Screenings.OrderByDescending(s => s.StartTime))
            {
                var totalSeats = (s.Cinema?.TotalRows ?? cinema.TotalRows) * (s.Cinema?.SeatsPerRow ?? cinema.SeatsPerRow);
                var booked = s.Reservations?.Count() ?? 0;
                screeningDtos.Add(new CinemaTicket.Models.Dto.ScreeningDto
                {
                    Id = s.Id,
                    MovieTitle = s.MovieTitle,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    CinemaName = s.Cinema?.Name ?? cinema.Name,
                    AvailableSeats = Math.Max(0, totalSeats - booked)
                });
            }

            return new CinemaTicket.Models.Dto.CinemaDto
            {
                Id = cinema.Id,
                Name = cinema.Name,
                RoomNumber = cinema.RoomNumber,
                TotalRows = cinema.TotalRows,
                SeatsPerRow = cinema.SeatsPerRow,
                Screenings = screeningDtos
            };
        }

        public async Task<IEnumerable<Screening>> GetUpcomingScreeningsAsync(int cinemaId)
        {
            var now = DateTime.Now;
            return await _db.Screenings
                .AsNoTracking()
                .Include(s => s.Cinema)
                .Where(s => s.CinemaId == cinemaId && s.StartTime > now)
                .OrderBy(s => s.StartTime)
                .ToListAsync();
        }

        public async Task<IEnumerable<CinemaTicket.Models.Dto.MovieDto>> GetMoviesByHallNameAsync(string hallName)
        {
            if (string.IsNullOrWhiteSpace(hallName)) return Array.Empty<CinemaTicket.Models.Dto.MovieDto>();
            var key = hallName.ToLower().Trim();
            var list = await _db.Screenings
                .AsNoTracking()
                .Include(s => s.Cinema)
                .Where(s => s.Cinema != null && (s.Cinema.Name ?? string.Empty).ToLower().Contains(key))
                .Select(s => s.MovieTitle)
                .Where(t => !string.IsNullOrEmpty(t))
                .Distinct()
                .ToListAsync();

            return list.Select(t => new CinemaTicket.Models.Dto.MovieDto { Title = t ?? string.Empty, ScreeningCount = 0 });
        }

        public async Task<IEnumerable<CinemaTicket.Models.Dto.MovieDto>> GetMoviesComingInDaysAsync(int days)
        {
            var now = DateTime.UtcNow;
            var end = now.AddDays(days);
            var list = await _db.Screenings
                .AsNoTracking()
                .Include(s => s.Cinema)
                .Where(s => s.StartTime >= now && s.StartTime <= end)
                .Select(s => s.MovieTitle)
                .Where(t => !string.IsNullOrEmpty(t))
                .Distinct()
                .ToListAsync();

            return list.Select(t => new CinemaTicket.Models.Dto.MovieDto { Title = t ?? string.Empty, ScreeningCount = 0 });
        }

        public async Task<IEnumerable<CinemaTicket.Models.Dto.MovieDto>> GetMoviesForCurrentDayAsync()
        {
            var today = DateTime.UtcNow.Date;
            var tomorrow = today.AddDays(1);
            var list = await _db.Screenings
                .AsNoTracking()
                .Include(s => s.Cinema)
                .Where(s => s.StartTime >= today && s.StartTime < tomorrow)
                .Select(s => s.MovieTitle)
                .Where(t => !string.IsNullOrEmpty(t))
                .Distinct()
                .ToListAsync();

            return list.Select(t => new CinemaTicket.Models.Dto.MovieDto { Title = t ?? string.Empty, ScreeningCount = 0 });
        }

        public async Task<IEnumerable<CinemaTicket.Models.Dto.ScreeningDto>> SearchScreeningsByKeywordAsync(string keyword, int days = 7)
        {
            if (string.IsNullOrWhiteSpace(keyword)) return Array.Empty<CinemaTicket.Models.Dto.ScreeningDto>();
            var now = DateTime.UtcNow;
            var end = now.AddDays(days);
            var key = keyword.ToLower().Trim();

            var screenings = await _db.Screenings
                .AsNoTracking()
                .Include(s => s.Cinema)
                .Where(s => (s.MovieTitle ?? string.Empty).ToLower().Contains(key)
                            && s.StartTime >= now && s.StartTime <= end)
                .OrderBy(s => s.StartTime)
                .ToListAsync();

            // Precompute reservation counts for the selected screenings
            var ids = screenings.Select(s => s.Id).ToList();
            var reservationCounts = await _db.Reservations
                .Where(r => ids.Contains(r.ScreeningId))
                .GroupBy(r => r.ScreeningId)
                .Select(g => new { Id = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Id, x => x.Count);

            return screenings.Select(s => new CinemaTicket.Models.Dto.ScreeningDto
            {
                Id = s.Id,
                MovieTitle = s.MovieTitle,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                CinemaName = s.Cinema?.Name ?? string.Empty,
                AvailableSeats = (s.Cinema?.TotalRows ?? 0) * (s.Cinema?.SeatsPerRow ?? 0) - (reservationCounts.ContainsKey(s.Id) ? reservationCounts[s.Id] : 0)
            }).ToList();
        }

        public async Task<Cinema> CreateAsync(Cinema model)
        {
            // check duplicate name (case-insensitive)
            var exists = await _db.Cinemas.AnyAsync(c => c.Name.ToLower().Trim() == (model.Name ?? string.Empty).ToLower().Trim());
            if (exists)
                throw new InvalidOperationException("This hall already exists.");

            _db.Cinemas.Add(model);
            await _db.SaveChangesAsync();
            return model;
        }

        public async Task UpdateAsync(Cinema model)
        {
            var exists = await _db.Cinemas.AnyAsync(c => c.Id != model.Id && c.Name.ToLower().Trim() == (model.Name ?? string.Empty).ToLower().Trim());
            if (exists)
                throw new InvalidOperationException("This hall already exists.");

            _db.Cinemas.Update(model);
            await _db.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var cinema = await _db.Cinemas.FindAsync(id);
            if (cinema == null) return;

            // Remove reservations for screenings in this cinema
            var screeningIds = await _db.Screenings.Where(s => s.CinemaId == id).Select(s => s.Id).ToListAsync();
            var reservations = _db.Reservations.Where(r => screeningIds.Contains(r.ScreeningId));
            _db.Reservations.RemoveRange(reservations);

            // Remove screenings for this cinema
            var screenings = _db.Screenings.Where(s => s.CinemaId == id);
            _db.Screenings.RemoveRange(screenings);

            // Remove the cinema
            _db.Cinemas.Remove(cinema);
            await _db.SaveChangesAsync();
        }
    }
}
