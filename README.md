# TableReserve - Restaurant Reservations & Menu

Diners reserve tables and pre-order dishes; restaurant managers run their tables and menu; admins see everything.
This repository is **Milestone 1** (full-stack MVC monolith). M2 splits it into microservices (see the end).

| Role | Can do |
|---|---|
| Diner | Search restaurants, check table availability by party size, book, pre-order, cancel own bookings |
| Restaurant Manager | Manage own restaurant's tables, menu (with dietary tags), see reservations, peak-hour report + CSV |
| Admin | Same as manager for any restaurant |

## Status

> `dotnet build` succeeds with 0 warnings, all 38 tests pass, and the `InitialCreate` migration is generated.
> The web app has **not yet been run against a live SQL Server** (no Docker on the authoring machine), so the
> start-up SQL scripts and the Ajax pages are untested end to end.

## Solution layout

```
src/TableReserve.Core   entities, service interfaces + implementations (business rules), models   (no EF, no web)
src/TableReserve.Data   EF Core DbContext, generic repository, SQL scripts (view/proc/trigger), seeding
src/TableReserve.Web    ASP.NET Core MVC: controllers, Razor views, filters, route constraint, static JS
tests/TableReserve.Tests  xUnit tests of the service layer against in-memory repositories
```

Dependencies point inwards: `Web -> Core <- Data`. Services depend only on `IRepository<T>`/`IReportRepository`
interfaces, so they are unit-testable without a database (SOLID: single responsibility per service,
dependency inversion via DI, open for new repositories).

## Run it

Prerequisites: .NET 8 SDK, SQL Server (Docker is easiest) and the EF tool.

```bash
dotnet tool install --global dotnet-ef

# SQL Server in Docker (on Apple Silicon enable Rosetta emulation in Docker Desktop)
docker run -e ACCEPT_EULA=Y -e "MSSQL_SA_PASSWORD=Your_strong_Passw0rd!" -p 1433:1433 \
  --name tablereserve-sql -d mcr.microsoft.com/mssql/server:2022-latest
```

The `InitialCreate` migration is in `src/TableReserve.Data/Migrations`. After changing entities, add another with
`dotnet ef migrations add <Name> --project src/TableReserve.Data --startup-project src/TableReserve.Web`.

Run the app. On start it applies migrations, installs the SQL view/procedure/trigger and seeds demo data:

```bash
dotnet run --project src/TableReserve.Web
```

Different server? Set `ConnectionStrings:DefaultConnection` (appsettings or user-secrets) and, for `dotnet ef`,
the `TABLERESERVE_CONNECTION` environment variable. Use `Database:AutoInitialize=false` to skip start-up setup.

Demo accounts (seeded test data, password `Passw0rd!` for all):
`diner@tablereserve.test`, `manager@tablereserve.test` (runs Saffron Table), `admin@tablereserve.test`.

Tests:

```bash
dotnet test
```

## How the M1 requirements are met

| Requirement | Where |
|---|---|
| MVC, Razor, layout, partials, Tag Helpers | `Views/` - `_Layout`, partials `_Availability`, `_MenuItems`, `_RestaurantList`; `asp-*` tag helpers throughout |
| 5+ entities, one-to-many, many-to-many | 9 entities in `Core/Entities`. Restaurant 1-* Table/TimeSlot/MenuItem/Reservation; **MenuItem *-* DietaryTag** (`MenuItemDietaryTags`) in `AppDbContext` |
| EF Core Code First + migrations, SQL Server | `AppDbContext`; `Data/Migrations/InitialCreate` |
| Repository + service layer, SOLID, DI | `IRepository<T>`/`Repository<T>`, services in `Core/Services`, registrations in `Program.cs` |
| Data Annotations (client + server) | `Web/Models/ViewModels.cs` + jquery-unobtrusive validation |
| Custom attribute | `[FutureOrToday]` - server `IsValid` + client adapter `validation-extensions.js` |
| `IValidatableObject` | `ReservationFormViewModel.Validate` (90-day window; notes for parties over 12) |
| Remote validation | `[Remote]` on `DiningTableId` -> `ReservationsController.CheckTable` |
| Custom + attribute routing, route constraint | `/menu/{restaurantId:int}` custom route; attribute routes in `ReservationsController`; custom `{partySize:partysize}` constraint (`PartySizeRouteConstraint`) |
| Cookies / Session | Cookie authentication with roles; Session remembers last party size/date |
| Custom action filter | `LogActionFilter` (timing/logging) and `BookingExceptionFilter` (exception handling) |
| Ajax | Live restaurant search, live menu dietary filter, availability by date + party size |
| SQL view / procedure / trigger / indexes | `Data/Sql/*.sql` (installed by `DatabaseInitializer`); indexes declared in `AppDbContext` (name, cuisine, dish name, reservation date, filtered unique double-booking guard) |
| Generics, LINQ, delegates/events, exceptions, file I/O | `IRepository<T>`, `CsvColumn<T>`/`Export<T>`; LINQ throughout services; `ReservationConfirmed` event; `BookingException`; CSV export via `StreamWriter` |
| xUnit tests (10+) | `tests/TableReserve.Tests` - 38 tests across the services |

### TableReserve features

- **Availability by party size** - `ReservationService.GetAvailabilityAsync` (best-fit tables first, past slots excluded).
- **Reservation with time-slot validation** - `ReservationService.CreateAsync` (slot belongs to restaurant, not already started,
  table fits the party, no clash) plus a filtered unique index as the database-level backstop.
- **Menu with dietary tags** - many-to-many; filter requires *all* selected tags.
- **Pre-orders** - dishes must belong to the booked restaurant; prices are snapshotted on each line.
- **Peak-hour report** - stored procedure `usp_PeakHourReport`, with CSV export.
- The **view** `vw_ReservationSummary` feeds the manager's reservation list; the **trigger** `trg_Reservation_StatusAudit`
  writes `ReservationAudits` rows when a status changes.

## Known limitations / notes

- Slot times are treated as the server's local time; M2 should store a restaurant time zone.
- Front-end libraries (Bootstrap, jQuery, jquery-validation) load from CDNs without SRI hashes - pin/self-host before production.
- The connection string in `appsettings.json` is a local-Docker default; M3 moves secrets to Azure Key Vault.
- .NET 8 reaches end of support in November 2026. To retarget, change `TargetFramework` and `EfVersion`
  in `Directory.Build.props`.

## Next: M2 (microservices)

The service boundaries already follow the planned split: **Restaurant** (restaurants, tables, slots),
**Reservation** (reservations, pre-orders, the `ReservationConfirmed` event -> Service Bus -> kitchen function),
**Menu** (items, tags; Redis-cached), behind an Ocelot gateway with JWT roles Diner / Manager / Admin.
