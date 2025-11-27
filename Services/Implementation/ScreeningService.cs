using CinemaTicket.Data;
using CinemaTicket.Models.DTOs;
using CinemaTicket.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicket.Services.Implementation
{
    public class ScreeningService : IScreeningService
    {
        private readonly ApplicationDbContext _context;

        public ScreeningService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Sync
        public IEnumerable<Screening> GetAll()
        {
            return _context.Screenings
                .Include(s => s.Cinema)
                .AsNoTracking()
                .ToList();
        }

        public Screening? GetById(int id)
        {
            return _context.Screenings
                .Include(s => s.Cinema)
                .AsNoTracking()
                .FirstOrDefault(s => s.Id == id);
        }

        public IEnumerable<Screening> GetByCinemaId(int cinemaId)
        {
            return _context.Screenings
                .Include(s => s.Cinema)
                .Where(s => s.CinemaId == cinemaId)
                .AsNoTracking()
                .ToList();
        }

        // Async
        public async Task<IEnumerable<Screening>> GetAllAsync()
        {
            return await _context.Screenings
                .Include(s => s.Cinema)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<Screening?> GetByIdAsync(int id)
        {
            return await _context.Screenings
                .Include(s => s.Cinema)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task<IEnumerable<Screening>> GetByCinemaIdAsync(int cinemaId)
        {
            return await _context.Screenings
                .Include(s => s.Cinema)
                .Where(s => s.CinemaId == cinemaId)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<IEnumerable<ScreeningDto>> GetUpcomingScreeningsAsync(DateTime? from = null, int? take = null)
        {
            var start = from ?? DateTime.Now;

            var query = _context.Screenings
                .Include(s => s.Cinema)
                .Where(s => s.StartTime >= start)
                .OrderBy(s => s.StartTime)
                .AsNoTracking();

            if (take is { } t && t > 0)
                query = query.Take(t);

            var screenings = await query.ToListAsync();
            return screenings.Select(MapToDto).ToList();
        }

        // CRUD (async)
        public async Task<Screening> CreateAsync(Screening screening)
        {
            _context.Screenings.Add(screening);
            await _context.SaveChangesAsync();
            return screening;
        }

        public async Task UpdateAsync(Screening screening)
        {
            _context.Screenings.Update(screening);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var entity = await _context.Screenings.FindAsync(id);
            if (entity is null) return;

            _context.Screenings.Remove(entity);
            await _context.SaveChangesAsync();
        }

        // Helper
        private ScreeningDto MapToDto(Screening s)
        {
            var totalSeats = (s.Cinema?.TotalRows ?? 0) * (s.Cinema?.SeatsPerRow ?? 0);
            var reserved = _context.Reservations.Count(r => r.ScreeningId == s.Id);

            return new ScreeningDto
            {
                Id = s.Id,
                CinemaId = s.CinemaId,
                MovieTitle = s.MovieTitle,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                CinemaName = s.Cinema?.Name ?? "Unknown",
                RoomNumber = s.Cinema?.RoomNumber ?? "Unknown",
                TotalSeats = totalSeats,
                AvailableSeats = totalSeats - reserved
            };
        }
    }
}