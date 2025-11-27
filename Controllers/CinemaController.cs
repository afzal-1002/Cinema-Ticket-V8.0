using System.Threading.Tasks;
using CinemaTicket.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using CinemaTicket.Models.DTOs;
using CinemaTicket.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CinemaTicket.Controllers
{
    public class CinemaController : Controller
    {
        private readonly ICinemaService _cinemaService;

        public CinemaController(ICinemaService cinemaService)
        {
            _cinemaService = cinemaService;
        }

        // GET: /Cinema
        public async Task<IActionResult> Index()
        {
            var cinemas = await _cinemaService.GetAllAsync();
            return View("Cinema-Index", cinemas);
        }

        // GET: /Cinema/Details/5
        public async Task<IActionResult> Details(int id)
        {
            // Use DTO for details so the view doesn't depend on EF entities
            var cinemaDto = await _cinemaService.GetCinemaDtoByIdAsync(id);
            if (cinemaDto == null)
            {
                return NotFound();
            }

            // Also provide upcoming screenings separately (DTO list)
            var upcoming = await _cinemaService.GetUpcomingScreeningsAsync(id);
            ViewBag.UpcomingScreenings = upcoming;

            return View("Cinema-Details", cinemaDto);
        }

        // POST: /Cinema/Search
        [HttpPost]
        public async Task<IActionResult> Search(string name, string op)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Please provide a cinema name to search for.";
                return RedirectToAction("Index");
            }

            var cinemas = await _cinemaService.GetAllAsync();
            var match = cinemas.FirstOrDefault(c => string.Equals(c.Name, name, System.StringComparison.OrdinalIgnoreCase))
                        ?? cinemas.FirstOrDefault(c => c.Name?.IndexOf(name, System.StringComparison.OrdinalIgnoreCase) >= 0);

            if (match == null)
            {
                TempData["Error"] = $"No cinema found matching '{name}'";
                return RedirectToAction("Index");
            }

            // op can be "details", "edit", or "delete"
            switch ((op ?? "details").ToLowerInvariant())
            {
                case "edit":
                    return RedirectToAction("Edit", new { id = match.Id });
                case "delete":
                    // perform delete via POST route: render a small confirmation view or redirect to Index with JS-driven confirmation
                    // We'll redirect to Index and set TempData to trigger guidance for deletion
                    TempData["Info"] = $"Found '{match.Name}'. Use the Delete button on its row to remove it.";
                    return RedirectToAction("Index");
                default:
                    return RedirectToAction("Details", new { id = match.Id });
            }
        }

        // GET: /Cinema/DetailsPartial/5
        public async Task<IActionResult> DetailsPartial(int id)
        {
            var cinema = await _cinemaService.GetByIdAsync(id);
            if (cinema == null) return NotFound();
            return PartialView("_CinemaDetailsPartial", cinema);
        }

        // GET: /Cinema/Create
        [HttpGet]
        public IActionResult Create()
        {
            var isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";
            if (!isAdmin) return Forbid();
            return View("Cinema-Create");
        }

        // POST: /Cinema/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Models.Entities.Cinema model)
        {
            var isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";
            if (!isAdmin) return Forbid();

            if (!ModelState.IsValid) return View("Cinema-Create", model);

            try
            {
                await _cinemaService.CreateAsync(model);
                TempData["Success"] = "Cinema hall added successfully.";
                return RedirectToAction("Index");
            }
            catch (System.Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Cinema-Create", model);
            }
        }

        // GET: /Cinema/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";
            if (!isAdmin) return Forbid();

            var cinema = await _cinemaService.GetByIdAsync(id);
            if (cinema == null) return NotFound();
            return View("Cinema-Edit", cinema);
        }

        // POST: /Cinema/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Models.Entities.Cinema model)
        {
            var isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";
            if (!isAdmin) return Forbid();

            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View("Cinema-Edit", model);

            try
            {
                await _cinemaService.UpdateAsync(model);
                TempData["Success"] = "Cinema hall updated successfully.";
                return RedirectToAction("Index");
            }
            catch (System.Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Cinema-Edit", model);
            }
        }

        // POST: /Cinema/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";
            if (!isAdmin) return Forbid();

            try
            {
                await _cinemaService.DeleteAsync(id);
                TempData["Success"] = "Cinema hall and related bookings removed.";
            }
            catch (System.Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction("Index");
        }
    }
}
