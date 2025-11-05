## Purpose

Short, targeted instructions to help AI coding agents contribute quickly to this ASP.NET Core (net9.0) Razor/MVC app.

## Quick repo summary (big picture)

- Project type: ASP.NET Core MVC (Razor views). Entry is `Program.cs` at repo root. Target framework appears to be .NET 9 (see bin/Debug/net9.0).
- Primary folders:
  - `Controllers/` — controller actions that return views (e.g. `HomeController.cs`).
  - `Data/` — EF Core DbContext (`ApplicationDbContext.cs`).
  - `Services/` — service interfaces (`IUserService.cs`) and implementations (`Services/Implementation/UserService.cs`).
  - `Models/Entities/` — entity classes (User, Reservation, Screening, Cinemas, SeatMapView).
  - `Views/` and `wwwroot/` — Razor views and static assets.

Typical flow: Controllers -> Services -> DbContext -> Entities -> Views. For UI changes, check `Views/*` and `wwwroot/*`.

## What I discovered that matters to agents (explicit, actionable)

- ApplicationDbContext: `Data/ApplicationDbContext.cs` defines DbSets for Users, Cinemas (note: plural/singular mismatches exist).
- Services: `Services/IUserService.cs` declares the contract. Implementation is in `Services/Implementation/UserService.cs`. Several services are not automatically registered in `Program.cs` — DI wiring is likely missing.
- Program startup: `Program.cs` currently calls `AddControllersWithViews()` and `MapStaticAssets()` but does not register `ApplicationDbContext` or `IUserService` — before adding DB usages, add proper service registrations (AddDbContext, AddScoped/AddSingleton as appropriate).
- Name/namespace mismatches: The entity files mostly use `CinemaId.Models.Entities` while other code references `CinemaTicket.Models`/`CinemaTicket.Models.Entities`. Filenames sometimes differ from types (e.g. `Secreening.cs` defines `Screening`). These inconsistencies will cause compiler errors; verify and normalize namespaces and class names when editing.

## Build / run / debug (developer workflows)

1. Restore & build quickly:

```bash
dotnet restore
dotnet build
```

2. Run the app locally from repo root (hot reload available if you add `dotnet watch`):

```bash
dotnet run
# or (if dotnet-watch is available): dotnet watch run
```

3. Verify DB wiring before using EF Core: ensure `builder.Services.AddDbContext<ApplicationDbContext>(...)` is present in `Program.cs`. If not, add it and configure a connection string in `appsettings.json` (or the `db`/Docker init) first.

4. Container / DB: there is a `Dockerfile` entry (folder present) and `docker-compose.yml` at repo root in this workspace tree — inspect them to understand local DB initialization. Also check `db/init.sql` for DB schema seeds (if present).

## Project-specific conventions / pitfalls

- Services live under `Services/` and implementations under `Services/Implementation/`. When adding a service:
  - Add the interface in `Services/` (if needed) and the implementation in `Services/Implementation/`.
  - Register the service in `Program.cs` (e.g., `builder.Services.AddScoped<IUserService, UserService>();`).

- Entities folder uses plural vs singular inconsistently: classes like `Cinemas` vs the DbContext expecting `Cinema`. When editing entities or DbContext, prefer singular class names (e.g., `Cinema`) and keep DbSet<T> types aligned.

- Namespace drift: many entity files use `CinemaId.Models.Entities` but other code refers to `CinemaTicket.*`. Normalize to a single root namespace (the project appears to be `CinemaTicket`).

- Static assets: `Program.cs` uses `MapStaticAssets()` and `.WithStaticAssets()` — preserve calls when changing routing.

## Integration points & important files to check before changes

- `Program.cs` — startup/service registration and middleware order (exception handler, HTTPS redirection, routing, authorization).
- `Data/ApplicationDbContext.cs` — EF Core model surface (DbSets). Update it when adding/removing entities.
- `Services/IUserService.cs` and `Services/Implementation/UserService.cs` — pattern example for business logic accessing `ApplicationDbContext`.
- `Models/Entities/*` — canonical domain objects; used by controllers/services and DB mapping.
- `Views/*` and `wwwroot/*` — UI and static assets. `Views/Shared/_Layout.cshtml` contains layout.

## Concrete examples for common tasks

- Add a new service:
  1. Create `Services/INewService.cs` (interface).
  2. Implement in `Services/Implementation/NewService.cs`.
  3. Register in `Program.cs`: `builder.Services.AddScoped<INewService, NewService>();`.

- Add a new entity:
  1. Add entity class to `Models/Entities/` with correct namespace `CinemaTicket.Models.Entities`.
  2. Add `public DbSet<NewEntity> NewEntities { get; set; }` to `ApplicationDbContext`.
  3. Add migrations / update DB (if using EF Migrations) or update `db/init.sql` used by Docker compose.

## Safety checklist for edits

- Run `dotnet build` after changes.
- Fix namespace/class name mismatches first if the build fails — look for files where filename and class name diverge (e.g., `Secreening.cs`).
- Confirm DI registrations in `Program.cs` for any added services or DbContext.

## When you can't find something

- If behavior relies on runtime configuration (connection strings, environment flags), check `appsettings.json` and `appsettings.Development.json` under repo root or the build output under `bin/Debug/net9.0/`.

## Where to look for more context

- `Controllers/`, `Services/`, `Data/`, `Models/Entities/`, `Views/Shared/_Layout.cshtml` and `wwwroot/`.
- If you need DB seed/schema: inspect `db/init.sql` and `docker-compose.yml` (compose may spin up DB and run init script).

## Quick note to humans reviewing agent PRs

- Watch for namespace/class mismatches introduced by an agent. These are the most common compile breakers in this repo.
- Prefer small commits that (1) fix namespaces, (2) register DI, (3) then add feature code.

---

If any part of this file is unclear or you want more detail for a specific area (e.g., Docker compose, DB init, or how static assets are wired), tell me which area to expand and I'll iterate.
