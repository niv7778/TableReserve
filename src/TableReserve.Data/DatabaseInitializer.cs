using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TableReserve.Core.Entities;

namespace TableReserve.Data;

/// <summary>Applies migrations, installs the SQL view/procedure/trigger, and seeds demo data.</summary>
public static class DatabaseInitializer
{
    // View first (nothing depends on it), then the procedure, then the trigger.
    private static readonly string[] SqlScripts =
    {
        "Sql.vw_ReservationSummary.sql",
        "Sql.usp_PeakHourReport.sql",
        "Sql.trg_Reservation_StatusAudit.sql"
    };

    public const string DemoPassword = "Passw0rd!";

    public static async Task InitializeAsync(AppDbContext db, IPasswordHasher<AppUser> hasher, bool seed = true)
    {
        if (!db.Database.GetMigrations().Any())
            throw new InvalidOperationException(
                "No EF migrations found. Run: dotnet ef migrations add InitialCreate " +
                "--project src/TableReserve.Data --startup-project src/TableReserve.Web");

        await db.Database.MigrateAsync();

        foreach (var script in SqlScripts)
            await db.Database.ExecuteSqlRawAsync(ReadScript(script));

        if (seed && !await db.Restaurants.AnyAsync())
            await SeedAsync(db, hasher);
    }

    private static string ReadScript(string resourceName)
    {
        using var stream = typeof(DatabaseInitializer).Assembly.GetManifestResourceStream(resourceName)
                           ?? throw new InvalidOperationException($"Embedded SQL script not found: {resourceName}");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static async Task SeedAsync(AppDbContext db, IPasswordHasher<AppUser> hasher)
    {
        var tags = new[] { "Vegetarian", "Vegan", "Gluten-Free", "Halal", "Nut-Free", "Dairy-Free" }
            .Select(n => new DietaryTag { Name = n }).ToList();
        db.DietaryTags.AddRange(tags);
        DietaryTag Tag(string name) => tags.First(t => t.Name == name);

        var slotTimes = new[] { "12:00", "13:30", "18:00", "19:30", "21:00" };
        var tableSizes = new[] { 2, 2, 4, 4, 6, 8 };

        var restaurants = new List<Restaurant>
        {
            Build("Saffron Table", "Indian", "12 Spice Lane", "Regional Indian cooking over a charcoal tandoor.",
                ("Paneer Tikka", "Charred cottage cheese with mint chutney", 9.50m, new[] { "Vegetarian", "Gluten-Free" }),
                ("Chana Masala", "Chickpeas in a spiced tomato gravy", 11.00m, new[] { "Vegan", "Gluten-Free", "Dairy-Free", "Nut-Free" }),
                ("Lamb Rogan Josh", "Slow-braised lamb, Kashmiri chilli", 16.50m, new[] { "Halal", "Gluten-Free" }),
                ("Butter Chicken", "Tandoori chicken in tomato-butter sauce", 15.00m, new[] { "Halal", "Nut-Free" }),
                ("Garlic Naan", "Leavened bread from the tandoor", 3.50m, new[] { "Vegetarian", "Nut-Free" }),
                ("Mango Lassi", "Yoghurt, mango, cardamom", 4.50m, new[] { "Vegetarian", "Gluten-Free", "Nut-Free" })),
            Build("Olive & Vine", "Mediterranean", "4 Harbour Road", "Sharing plates, olive oil and wood-fired bread.",
                ("Falafel Plate", "Crisp falafel, hummus, pickles", 10.00m, new[] { "Vegan", "Dairy-Free", "Nut-Free" }),
                ("Halloumi Salad", "Grilled halloumi, pomegranate, mint", 11.50m, new[] { "Vegetarian", "Gluten-Free", "Nut-Free" }),
                ("Grilled Sea Bass", "Whole fish, lemon, capers", 19.00m, new[] { "Gluten-Free", "Dairy-Free", "Nut-Free" }),
                ("Lamb Souvlaki", "Skewers, tzatziki, flatbread", 15.50m, new[] { "Halal", "Nut-Free" }),
                ("Baklava", "Filo, pistachio, honey", 6.00m, new[] { "Vegetarian" }),
                ("Greek Salad", "Tomato, cucumber, feta, olives", 8.50m, new[] { "Vegetarian", "Gluten-Free", "Nut-Free" })),
            Build("Harbour Grill", "Seafood", "88 Quay Street", "Day-boat seafood grilled over coals.",
                ("Grilled Prawns", "Garlic and chilli butter", 14.00m, new[] { "Gluten-Free", "Nut-Free" }),
                ("Fish & Chips", "Beer-battered hake, hand-cut chips", 13.50m, new[] { "Dairy-Free", "Nut-Free" }),
                ("Mushroom Risotto", "Wild mushroom, parmesan", 12.50m, new[] { "Vegetarian", "Gluten-Free", "Nut-Free" }),
                ("Charred Corn", "Lime, chilli salt", 5.50m, new[] { "Vegan", "Gluten-Free", "Dairy-Free", "Nut-Free" }),
                ("Seafood Platter", "Crab, prawns, mussels, oysters", 34.00m, new[] { "Gluten-Free", "Nut-Free" }),
                ("Sticky Toffee Pudding", "Date sponge, toffee sauce", 7.00m, new[] { "Vegetarian", "Nut-Free" }))
        };
        db.Restaurants.AddRange(restaurants);

        Restaurant Build(string name, string cuisine, string address, string description,
            params (string Name, string Description, decimal Price, string[] Tags)[] dishes)
        {
            var r = new Restaurant { Name = name, Cuisine = cuisine, Address = address, Description = description };
            for (var i = 0; i < tableSizes.Length; i++)
                r.Tables.Add(new DiningTable { Label = $"T{i + 1}", Capacity = tableSizes[i] });
            foreach (var s in slotTimes)
            {
                var start = TimeOnly.Parse(s);
                r.TimeSlots.Add(new TimeSlot { StartTime = start, EndTime = start.AddMinutes(90) });
            }
            foreach (var d in dishes)
            {
                var item = new MenuItem { Name = d.Name, Description = d.Description, Price = d.Price };
                foreach (var t in d.Tags) item.Tags.Add(Tag(t));
                r.MenuItems.Add(item);
            }
            return r;
        }

        await db.SaveChangesAsync();

        AppUser User(string email, string name, string role, int? restaurantId = null)
        {
            var u = new AppUser { Email = email, FullName = name, Role = role, RestaurantId = restaurantId };
            u.PasswordHash = hasher.HashPassword(u, DemoPassword);
            return u;
        }

        var diner = User("diner@tablereserve.test", "Demo Diner", Roles.Diner);
        db.AppUsers.AddRange(
            User("admin@tablereserve.test", "Demo Admin", Roles.Admin),
            User("manager@tablereserve.test", "Demo Manager", Roles.Manager, restaurants[0].Id),
            diner);
        await db.SaveChangesAsync();

        // Three weeks of past reservations, heavier in the evening, so the peak-hour report has data.
        var today = DateOnly.FromDateTime(DateTime.Today);
        foreach (var r in restaurants)
        {
            var tables = r.Tables.OrderBy(t => t.Id).ToList();
            var slots = r.TimeSlots.OrderBy(s => s.StartTime).ToList();
            for (var day = 1; day <= 21; day++)
            {
                for (var si = 0; si < slots.Count; si++)
                {
                    var bookings = si switch { 0 => 1, 1 => 1, 2 => 3, 3 => 4, _ => 2 };
                    for (var k = 0; k < bookings; k++)
                    {
                        var table = tables[(k + day) % tables.Count];
                        db.Reservations.Add(new Reservation
                        {
                            RestaurantId = r.Id,
                            DiningTableId = table.Id,
                            TimeSlotId = slots[si].Id,
                            AppUserId = diner.Id,
                            Date = today.AddDays(-day),
                            PartySize = Math.Max(1, Math.Min(table.Capacity, 2 + (day + k) % 4)),
                            Status = ReservationStatus.Confirmed,
                            CreatedAt = DateTime.UtcNow.AddDays(-day - 2)
                        });
                    }
                }
            }
        }
        await db.SaveChangesAsync();
    }
}
