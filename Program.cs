using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;
using Microsoft.Extensions.Logging;
using System;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add session support
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
});

// Register ApplicationDbContext using SQLite provider (file-based DB)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
// Configure MySQL provider (Pomelo) using a fixed server version to avoid auto-detect attempting a live connection at startup
var serverVersion = new MySqlServerVersion(new Version(8, 0, 32));
builder.Services.AddDbContext<CinemaTicket.Data.ApplicationDbContext>(options =>
    options.UseMySql(connectionString, serverVersion, mySqlOptions =>
    {
        // Enable transient failure resiliency (retries)
        mySqlOptions.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
        mySqlOptions.CommandTimeout(60);
    }));

// Register services
builder.Services.AddScoped<CinemaTicket.Services.IUserService, CinemaTicket.Services.Implementation.UserService>();
builder.Services.AddScoped<CinemaTicket.Services.IReservationService, CinemaTicket.Services.Implementation.ReservationService>();
builder.Services.AddScoped<CinemaTicket.Services.ICinemaService, CinemaTicket.Services.Implementation.CinemaService>();
builder.Services.AddScoped<CinemaTicket.Services.IMovieService, CinemaTicket.Services.Implementation.MovieService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapStaticAssets();

// Add an alias route for CinemaController
app.MapControllerRoute(
    name: "cinemas_alias",
    pattern: "Cinemas/{action=Index}/{id?}",
    defaults: new { controller = "Cinema" })
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// ensure DB is created and seed cinemas (wrapped in try/catch to avoid crashing if DB is unreachable)
using (var scope = app.Services.CreateScope())
{
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<CinemaTicket.Data.ApplicationDbContext>();
        db.Database.EnsureCreated();

        // Seed cinemas if empty
        if (!db.Cinemas.Any())
        {
            db.Cinemas.AddRange(new[] {
                new CinemaTicket.Models.Entities.Cinema { Name = "Grand Cinema", RoomNumber = "Room 1", TotalRows = 8, SeatsPerRow = 10 },
                new CinemaTicket.Models.Entities.Cinema { Name = "City Pictures", RoomNumber = "Hall A", TotalRows = 6, SeatsPerRow = 8 },
                new CinemaTicket.Models.Entities.Cinema { Name = "Movie Palace", RoomNumber = "Main", TotalRows = 10, SeatsPerRow = 12 }
            });
            db.SaveChanges();
        }
    }
    catch (Exception ex)
    {
        // Log and continue — the DB might be temporarily unavailable (container not yet up)
        var logger = scope.ServiceProvider.GetService<ILogger<Program>>();
        logger?.LogWarning(ex, "Database initialization failed. The application will continue but DB-related features may not work until the DB is available.");
    }
}

app.Run();
