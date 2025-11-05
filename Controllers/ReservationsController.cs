using Microsoft.AspNetCore.Mvc;
using CinemaTicket.Data;
using CinemaTicket.Models.Entities;
using System.Linq;
using System;

namespace CinemaTicket.Controllers
{
    public class ReservationsController : BaseController
    {
        private readonly ApplicationDbContext _context;

        public ReservationsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Reservations/Create
        public IActionResult Create()
        {
            ViewBag.Screenings = _context.Screenings.ToList();
            return View();
        }

        // POST: /Reservations/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Reservation model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Users");

            model.UserId = userId.Value;
            _context.Reservations.Add(model);
            _context.SaveChanges();
            return RedirectToAction("Index", "Home");
        }

        // GET: /Reservations/Edit/5
        public IActionResult Edit(int id)
        {
            var reservation = _context.Reservations.Find(id);
            if (reservation == null)
                return NotFound();
            return View(reservation);
        }

        // POST: /Reservations/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Reservation model)
        {
            if (id != model.Id)
                return BadRequest();
            var reservation = _context.Reservations.Find(id);
            if (reservation == null)
                return NotFound();
            reservation.SeatNumber = model.SeatNumber;
            reservation.ScreeningId = model.ScreeningId;
            _context.Reservations.Update(reservation);
            _context.SaveChanges();
            return RedirectToAction("Index", "Home");
        }

        // POST: /Reservations/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var reservation = _context.Reservations.Find(id);
            if (reservation == null)
                return NotFound();
            _context.Reservations.Remove(reservation);
            _context.SaveChanges();
            return RedirectToAction("Index", "Home");
        }
    }
}
