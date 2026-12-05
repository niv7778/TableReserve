using Microsoft.AspNetCore.Identity;
using TableReserve.Core.Entities;
using TableReserve.Core.Exceptions;
using TableReserve.Core.Models;
using TableReserve.Core.Services;

namespace TableReserve.Tests;

public class MenuServiceTests
{
    private readonly InMemoryRepository<MenuItem> _items = new();
    private readonly InMemoryRepository<DietaryTag> _tags = new();
    private readonly InMemoryRepository<PreOrder> _preOrders = new();
    private readonly MenuService _service;

    private readonly DietaryTag _vegan = new() { Id = 1, Name = "Vegan" };
    private readonly DietaryTag _glutenFree = new() { Id = 2, Name = "Gluten-Free" };

    public MenuServiceTests()
    {
        _service = new MenuService(_items, _tags, _preOrders);
        _tags.Items.AddRange(new[] { _vegan, _glutenFree });
        _items.Items.AddRange(new[]
        {
            new MenuItem { Id = 1, RestaurantId = 1, Name = "Chana Masala", Description = "chickpeas", Tags = { _vegan, _glutenFree } },
            new MenuItem { Id = 2, RestaurantId = 1, Name = "Naan", Description = "bread", Tags = { _vegan } },
            new MenuItem { Id = 3, RestaurantId = 1, Name = "Steak", Description = "beef" },
            new MenuItem { Id = 4, RestaurantId = 1, Name = "Hidden", IsAvailable = false },
            new MenuItem { Id = 5, RestaurantId = 2, Name = "Elsewhere", Tags = { _vegan } }
        });
    }

    [Fact]
    public async Task Menu_WithTwoTags_ReturnsOnlyDishesCarryingBoth()
    {
        var menu = await _service.GetMenuAsync(1, new[] { 1, 2 });

        Assert.Equal(new[] { "Chana Masala" }, menu.Select(m => m.Name));
    }

    [Fact]
    public async Task Menu_WithOneTag_ReturnsEveryMatchingDishOfThatRestaurantOnly()
    {
        var menu = await _service.GetMenuAsync(1, new[] { 1 });

        Assert.Equal(new[] { "Chana Masala", "Naan" }, menu.Select(m => m.Name));
    }

    [Fact]
    public async Task Menu_SearchIsCaseInsensitiveAndHidesUnavailableDishes()
    {
        Assert.Equal(new[] { "Steak" }, (await _service.GetMenuAsync(1, search: "STEAK")).Select(m => m.Name));
        Assert.DoesNotContain(await _service.GetMenuAsync(1), m => m.Name == "Hidden");
        Assert.Contains(await _service.GetMenuAsync(1, onlyAvailable: false), m => m.Name == "Hidden");
    }

    [Fact]
    public async Task SaveItem_ByManagerOfAnotherRestaurant_IsForbidden()
    {
        var input = new MenuItemInput(null, 1, "New dish", null, 9m, true, Array.Empty<int>());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _service.SaveItemAsync(input, new UserContext(7, Roles.Manager, 2)));
    }

    [Fact]
    public async Task SaveItem_ReplacesTheDishTags()
    {
        var input = new MenuItemInput(2, 1, "Naan", "bread", 3m, true, new[] { 2 });

        var saved = await _service.SaveItemAsync(input, new UserContext(7, Roles.Manager, 1));

        Assert.Equal(new[] { 2 }, saved.Tags.Select(t => t.Id));
    }

    [Fact]
    public async Task DeleteItem_ThatWasPreOrdered_IsHiddenNotRemoved()
    {
        _preOrders.Items.Add(new PreOrder { Id = 1, MenuItemId = 3, ReservationId = 1, Quantity = 1 });

        await _service.DeleteItemAsync(3, new UserContext(7, Roles.Manager, 1));

        var steak = _items.Items.Single(m => m.Id == 3);
        Assert.False(steak.IsAvailable);
    }
}

public class CsvExportServiceTests
{
    private readonly CsvExportService _csv = new();

    [Fact]
    public void Escape_QuotesCellsContainingCommasAndQuotes()
    {
        Assert.Equal("\"a,b\"", CsvExportService.Escape("a,b"));
        Assert.Equal("\"say \"\"hi\"\"\"", CsvExportService.Escape("say \"hi\""));
        Assert.Equal("plain", CsvExportService.Escape("plain"));
    }

    [Fact]
    public void Escape_DefusesSpreadsheetFormulasButKeepsNegativeNumbers()
    {
        Assert.Equal("'=SUM(A1:A2)", CsvExportService.Escape("=SUM(A1:A2)"));
        Assert.Equal("-5", CsvExportService.Escape("-5"));
    }

    [Fact]
    public void ExportPeakHours_WritesHeaderAndOneLinePerRow()
    {
        var rows = new[]
        {
            new PeakHourRow { SlotStart = new TimeOnly(19, 30), Reservations = 12, Covers = 40 },
            new PeakHourRow { SlotStart = new TimeOnly(12, 0), Reservations = 3, Covers = 8 }
        };

        var text = System.Text.Encoding.UTF8.GetString(_csv.ExportPeakHours(rows));
        var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(new[] { "Slot start,Reservations,Covers", "19:30,12,40", "12:00,3,8" }, lines);
    }

    [Fact]
    public void Export_Generic_UsesTheColumnDelegates()
    {
        var columns = new List<CsvColumn<string>> { new("Name", s => s), new("Length", s => s.Length.ToString()) };

        var text = System.Text.Encoding.UTF8.GetString(_csv.Export(new[] { "ab", "cde" }, columns));

        Assert.StartsWith("Name,Length", text);
        Assert.Contains("cde,3", text);
    }
}

public class AuthServiceTests
{
    private readonly InMemoryRepository<AppUser> _users = new();
    private readonly AuthService _service;

    public AuthServiceTests() => _service = new AuthService(_users, new PasswordHasher<AppUser>());

    [Fact]
    public async Task Register_CreatesADinerWithAHashedPassword()
    {
        var user = await _service.RegisterDinerAsync("  New@Example.com ", "New Diner", "Sup3rSecret!");

        Assert.Equal("new@example.com", user.Email);
        Assert.Equal(Roles.Diner, user.Role);
        Assert.NotEqual("Sup3rSecret!", user.PasswordHash);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Throws()
    {
        await _service.RegisterDinerAsync("a@example.com", "A", "Sup3rSecret!");

        await Assert.ThrowsAsync<BookingException>(
            () => _service.RegisterDinerAsync("A@EXAMPLE.COM", "B", "An0therSecret!"));
    }

    [Fact]
    public async Task Register_ShortPassword_Throws()
    {
        await Assert.ThrowsAsync<BookingException>(
            () => _service.RegisterDinerAsync("a@example.com", "A", "short"));
    }

    [Fact]
    public async Task Validate_AcceptsTheRightPasswordAndRejectsTheWrongOne()
    {
        await _service.RegisterDinerAsync("a@example.com", "A", "Sup3rSecret!");

        Assert.NotNull(await _service.ValidateAsync("a@example.com", "Sup3rSecret!"));
        Assert.Null(await _service.ValidateAsync("a@example.com", "wrong"));
        Assert.Null(await _service.ValidateAsync("nobody@example.com", "Sup3rSecret!"));
    }
}

public class ReportServiceTests
{
    private readonly FakeReportRepository _repo = new();
    private readonly ReportService _service;
    private static readonly DateOnly D1 = new(2030, 1, 1);
    private static readonly DateOnly D2 = new(2030, 1, 31);

    public ReportServiceTests() => _service = new ReportService(_repo);

    [Fact]
    public async Task Manager_IsAlwaysScopedToTheirOwnRestaurant()
    {
        await _service.GetPeakHoursAsync(new UserContext(1, Roles.Manager, 7), D1, D2, restaurantId: 99);

        Assert.Equal(7, _repo.LastRestaurantId);
    }

    [Fact]
    public async Task Admin_CanChooseARestaurantOrSeeAll()
    {
        var admin = new UserContext(1, Roles.Admin, null);

        await _service.GetPeakHoursAsync(admin, D1, D2, restaurantId: 3);
        Assert.Equal(3, _repo.LastRestaurantId);

        await _service.GetPeakHoursAsync(admin, D1, D2, restaurantId: null);
        Assert.Null(_repo.LastRestaurantId);
    }

    [Fact]
    public async Task Diner_CannotRunReports()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.GetPeakHoursAsync(new UserContext(1, Roles.Diner, null), D1, D2, null));
    }

    [Fact]
    public async Task StartAfterEnd_Throws()
    {
        await Assert.ThrowsAsync<BookingException>(() =>
            _service.GetPeakHoursAsync(new UserContext(1, Roles.Admin, null), D2, D1, null));
    }
}
