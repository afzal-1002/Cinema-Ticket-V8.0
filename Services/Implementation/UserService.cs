using System;
using CinemaTicket.Models.Entities;
using CinemaTicket.Models.DTOs;
using CinemaTicket.Data; // For ApplicationDbContext
using Microsoft.EntityFrameworkCore; // For EF Core functionalities
using System.Linq;
using System.Collections.Generic;

namespace CinemaTicket.Services.Implementation
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext _context;

        public UserService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Authenticate (Login)
        public User? Authenticate(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                return null;

            var user = _context.Users
                .SingleOrDefault(x => x.Username == username && x.Password == password);

            return user;
        }

        // Get single user
        public User? GetById(int id)
        {
            return _context.Users.Find(id);
        }

        public User? GetByName(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return null;

            return _context.Users
                .SingleOrDefault(x => x.Username == username);
        }

        // Removed: GetByRole. Use IsAdmin property for admin filtering.

        public IEnumerable<User> GetAdmins()
        {
            return _context.Users.Where(x => x.IsAdmin).ToList();
        }

        public IEnumerable<User> GetRegularUsers()
        {
            return _context.Users.Where(x => !x.IsAdmin).ToList();
        }

        // Get users
        public IEnumerable<User> GetAll()
        {
            return _context.Users.ToList();
        }

        // Create
        public User Create(User user, string password)
        {
            if (user == null)
                throw new ArgumentNullException(nameof(user));

            if (string.IsNullOrWhiteSpace(password))
                throw new Exception("Password is required");

            // Check unique username
            if (_context.Users.Any(x => x.Username == user.Username))
                throw new Exception($"Username '{user.Username}' is already taken");

            // Check unique email
            if (!string.IsNullOrWhiteSpace(user.Email) && _context.Users.Any(x => x.Email == user.Email))
                throw new Exception($"Email '{user.Email}' is already in use");

            user.Password = password; // in real app: hash this
            _context.Users.Add(user);
            _context.SaveChanges();

            return user;
        }

        // Update
        public void Update(User userParam, string password = null)
        {
            if (userParam == null)
                throw new ArgumentNullException(nameof(userParam));

            var user = _context.Users.Find(userParam.Id);

            if (user == null)
                throw new Exception("User not found");

            // Username changed? check if new username is taken
            if (userParam.Username != user.Username)
            {
                if (_context.Users.Any(x => x.Username == userParam.Username))
                    throw new Exception($"Username '{userParam.Username}' is already taken");
            }

            // Update basic fields
            user.Username = userParam.Username;
            user.FirstName = userParam.FirstName;
            user.LastName = userParam.LastName;
            user.Email = userParam.Email;
            user.PhoneNumber = userParam.PhoneNumber;
            user.IsAdmin = userParam.IsAdmin;

            // Update password if provided
            if (!string.IsNullOrWhiteSpace(password))
            {
                user.Password = password; // again, normally hashed
            }

            _context.Users.Update(user);
            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateConcurrencyException)
            {
                // someone else updated/deleted the user concurrently
                throw new Exception("The user was modified by another process. Please reload the user and try again.");
            }
        }

        // Delete
        public void Delete(int id)
        {
            var user = _context.Users.Find(id);
            if (user != null)
            {
                _context.Users.Remove(user);
                try
                {
                    _context.SaveChanges();
                }
                catch (DbUpdateConcurrencyException)
                {
                    throw new Exception("The user was modified by another process. Delete aborted.");
                }
            }
        }
    }

}
