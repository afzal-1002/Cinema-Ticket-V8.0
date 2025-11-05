using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using CinemaTicket.Services;
using CinemaTicket.Models.Entities;
using System;

namespace CinemaTicket.Controllers
{
    public class UsersController : BaseController
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        // GET: /Users/Register
        [HttpGet]
        public IActionResult Register()
        {
            return View("User-Register");
        }

        // POST: /Users/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(User model, string password)
        {
            if (!ModelState.IsValid)
                return View("User-Register", model);

            try
            {
                // New registrations are always regular users (not admin)
                model.IsAdmin = false;
                
                var created = _userService.Create(model, password);
                // Set session
                HttpContext.Session.SetInt32("UserId", created.Id);
                HttpContext.Session.SetString("IsAdmin", "false");
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("User-Register", model);
            }
        }

        // GET: /Users/SignUp
        [HttpGet]
        public IActionResult SignUp()
        {
            return View("User-SignUp");
        }

        // POST: /Users/SignUp
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SignUp(User model)
        {
            if (!ModelState.IsValid)
                return View("User-SignUp", model);

            try
            {
                // New registrations are always regular users (not admin)
                model.IsAdmin = false;
                
                var created = _userService.Create(model, model.Password);
                // Set session
                HttpContext.Session.SetInt32("UserId", created.Id);
                HttpContext.Session.SetString("IsAdmin", "false");
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("User-SignUp", model);
            }
        }

        // GET: /Users/Login
        [HttpGet]
        public IActionResult Login()
        {
            return View("User-Login");
        }

        // POST: /Users/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string username, string password)
        {
            var user = _userService.Authenticate(username, password);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password");
                return View("User-Login");
            }

            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("IsAdmin", user.IsAdmin.ToString().ToLower());
            return RedirectToAction("Index", "Home");
        }

        // Logout (supports both GET and POST)
        [HttpGet]
        [HttpPost]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Welcome", "Home");
        }

        // GET: /Users/List
        [HttpGet]
        public IActionResult List()
        {
            var sessionId = HttpContext.Session.GetInt32("UserId");
            if (sessionId == null)
                return RedirectToAction("Login");

            var currentUser = _userService.GetById(sessionId.Value);
            if (!currentUser.IsAdmin)
                return Forbid();

            var users = _userService.GetAll();
            return View("User-List", users);
        }

        // GET: /Users/Edit/5
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var sessionId = HttpContext.Session.GetInt32("UserId");
            if (sessionId == null)
                return RedirectToAction("Login");

            var currentUser = _userService.GetById(sessionId.Value);
            if (currentUser == null)
                return NotFound();

            // Only allow editing if user is admin or editing their own profile
            if (!currentUser.IsAdmin && sessionId != id)
                return Forbid();

            var user = _userService.GetById(id);
            if (user == null)
                return NotFound();

            ViewBag.IsAdmin = currentUser.IsAdmin;
            return View("User-Edit", user);
        }

        // POST: /Users/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, User model, string password)
        {
            if (id != model.Id)
                return BadRequest();

            var sessionId = HttpContext.Session.GetInt32("UserId");
            if (sessionId == null)
                return RedirectToAction("Login");

            var currentUser = _userService.GetById(sessionId.Value);
            if (currentUser == null)
                return NotFound();

            // Only allow editing if user is admin or editing their own profile
            if (!currentUser.IsAdmin && sessionId != id)
                return Forbid();

            // Only allow changing IsAdmin flag if current user is admin
            if (!currentUser.IsAdmin)
                model.IsAdmin = false;

            try
            {
                _userService.Update(model, string.IsNullOrWhiteSpace(password) ? null : password);
                return RedirectToAction(currentUser.IsAdmin ? "List" : "Details", new { id = model.Id });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                ViewBag.IsAdmin = currentUser.IsAdmin;
                return View("User-Edit", model);
            }
        }

        // GET: /Users/Details/5
        [HttpGet]
        public IActionResult Details(int id)
        {
            var user = _userService.GetById(id);
            if (user == null)
                return NotFound();

            return View("User-Details", user);
        }
    }
}
