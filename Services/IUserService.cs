using CinemaTicket.Models.Entities;
using System.Collections.Generic;
using CinemaTicket.Models.DTOs;

namespace CinemaTicket.Services
{
public interface IUserService
{
    // Login / authentication
    User? Authenticate(string username, string password);

    // Get single user
    User? GetById(int id);
    User? GetByName(string username);

    // Get users
    IEnumerable<User> GetAll();
    // IEnumerable<User> GetByRole(string role); // Removed: no Role property in User

    // CRUD
    User Create(User user, string password);
    void Update(User user, string password = null);
    void Delete(int id);
}

}