using TableReserve.Core.Entities;
using TableReserve.Core.Exceptions;
using TableReserve.Core.Models;

namespace TableReserve.Tests;

public class ReservationServiceTests
{
    private readonly Fixture _f = new();

    // ---- availability ---------------------------------------------------------------------

    [Fact]
    public async Task Availability_OnlyOffersTablesBigEnoughForTheParty()
    {
        var slots = await _f.Service.GetAvailabilityAsync(1, Fixture.Tomorrow, partySize: 5);

        var evening = slots.Single(s => s.Slot.Id == 2);
        Assert.Equal(new[] { 3 }, evening.Tables.Select(t => t.Id));   // only the 8-seater
    }

    [Fact]
    public async Task Availability_ListsBestFitTableFirst()
    {
        var slots = await _f.Service.GetAvailabilityAsync(1, Fixture.Tomorrow, partySize: 2);

        Assert.Equal(new[] { 1, 2, 3 }, slots.Single(s => s.Slot.Id == 2).Tables.Select(t => t.Id));
    }

    [Fact]
    public async Task Availability_ExcludesTablesAlreadyBookedForThatSlotOnly()
    {
        _f.AddReservation(tableId: 2, slotId: 2, Fixture.Tomorrow);

        var slots = await _f.Service.GetAvailabilityAsync(1, Fixture.Tomorrow, partySize: 3);

        Assert.DoesNotContain(slots.Single(s => s.Slot.Id == 2).Tables, t => t.Id == 2);
        Assert.Contains(slots.Single(s => s.Slot.Id == 3).Tables, t => t.Id == 2);
    }

    [Fact]
    public async Task Availability_IgnoresCancelledReservations()
    {
        _f.AddReservation(tableId: 2, slotId: 2, Fixture.Tomorrow, ReservationStatus.Cancelled);

        var slots = await _f.Service.GetAvailabilityAsync(1, Fixture.Tomorrow, partySize: 3);

        Assert.Contains(slots.Single(s => s.Slot.Id == 2).Tables, t => t.Id == 2);
    }

    [Fact]
    public async Task Availability_SlotThatAlreadyStartedTodayHasNoTables()
    {
        var slots = await _f.Service.GetAvailabilityAsync(1, Fixture.Today, partySize: 2);

        Assert.False(slots.Single(s => s.Slot.Id == 1).IsAvailable);   // 09:00 < now (10:00)
        Assert.True(slots.Single(s => s.Slot.Id == 2).IsAvailable);    // 18:00 still ahead
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public async Task Availability_RejectsPartySizeOutsideTheLimits(int partySize)
    {
        await Assert.ThrowsAsync<BookingException>(
            () => _f.Service.GetAvailabilityAsync(1, Fixture.Tomorrow, partySize));
    }

    // ---- create -----------------------------------------------------------------------------

    [Fact]
    public async Task Create_ValidRequest_IsConfirmedAndRaisesTheEvent()
    {
        Reservation? announced = null;
        _f.Service.ReservationConfirmed += (_, e) => announced = e.Reservation;

        var created = await _f.Service.CreateAsync(Fixture.Command());

        Assert.Equal(ReservationStatus.Confirmed, created.Status);
        Assert.Single(_f.Reservations.Items);
        Assert.Same(created, announced);
    }

    [Fact]
    public async Task Create_PartyLargerThanTableCapacity_Throws()
    {
        var ex = await Assert.ThrowsAsync<BookingException>(
            () => _f.Service.CreateAsync(Fixture.Command(tableId: 1, partySize: 4)));

        Assert.Contains("seats 2", ex.Message);
        Assert.Empty(_f.Reservations.Items);
    }

    [Fact]
    public async Task Create_TableAlreadyBooked_Throws()
    {
        _f.AddReservation(tableId: 2, slotId: 2, Fixture.Tomorrow);

        await Assert.ThrowsAsync<BookingException>(() => _f.Service.CreateAsync(Fixture.Command()));
    }

    [Fact]
    public async Task Create_SlotThatAlreadyStarted_Throws()
    {
        await Assert.ThrowsAsync<BookingException>(
            () => _f.Service.CreateAsync(Fixture.Command(slotId: 1, date: Fixture.Today)));
    }

    [Fact]
    public async Task Create_SlotFromAnotherRestaurant_Throws()
    {
        // slot 4 belongs to restaurant 2 but the request is for restaurant 1
        await Assert.ThrowsAsync<BookingException>(() => _f.Service.CreateAsync(Fixture.Command(slotId: 4)));
    }

    [Fact]
    public async Task Create_TableFromAnotherRestaurant_Throws()
    {
        await Assert.ThrowsAsync<BookingException>(() => _f.Service.CreateAsync(Fixture.Command(tableId: 4)));
    }

    // ---- cancel -----------------------------------------------------------------------------

    [Fact]
    public async Task Cancel_ByTheOwner_MarksCancelled()
    {
        var r = _f.AddReservation(2, 2, Fixture.Tomorrow, userId: 10);

        await _f.Service.CancelAsync(r.Id, new UserContext(10, Roles.Diner, null));

        Assert.Equal(ReservationStatus.Cancelled, r.Status);
    }

    [Fact]
    public async Task Cancel_ByAnotherDiner_IsForbidden()
    {
        var r = _f.AddReservation(2, 2, Fixture.Tomorrow, userId: 10);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _f.Service.CancelAsync(r.Id, new UserContext(99, Roles.Diner, null)));
        Assert.Equal(ReservationStatus.Confirmed, r.Status);
    }

    [Fact]
    public async Task Cancel_ByManagerOfTheSameRestaurant_IsAllowed()
    {
        var r = _f.AddReservation(2, 2, Fixture.Tomorrow, userId: 10, restaurantId: 1);

        await _f.Service.CancelAsync(r.Id, new UserContext(50, Roles.Manager, 1));

        Assert.Equal(ReservationStatus.Cancelled, r.Status);
    }

    [Fact]
    public async Task Cancel_ByManagerOfAnotherRestaurant_IsForbidden()
    {
        var r = _f.AddReservation(2, 2, Fixture.Tomorrow, userId: 10, restaurantId: 1);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _f.Service.CancelAsync(r.Id, new UserContext(50, Roles.Manager, 2)));
    }

    // ---- pre-orders -------------------------------------------------------------------------

    [Fact]
    public async Task PreOrder_DishFromAnotherRestaurant_Throws()
    {
        var r = _f.AddReservation(2, 2, Fixture.Tomorrow, userId: 10);

        await Assert.ThrowsAsync<BookingException>(() => _f.Service.SavePreOrderAsync(
            r.Id, new UserContext(10, Roles.Diner, null), new Dictionary<int, int> { [3] = 1 }));
        Assert.Empty(_f.PreOrders.Items);
    }

    [Fact]
    public async Task PreOrder_ReplacesPreviousLinesAndSnapshotsPrices()
    {
        var r = _f.AddReservation(2, 2, Fixture.Tomorrow, userId: 10);
        var diner = new UserContext(10, Roles.Diner, null);

        await _f.Service.SavePreOrderAsync(r.Id, diner, new Dictionary<int, int> { [1] = 2 });
        await _f.Service.SavePreOrderAsync(r.Id, diner, new Dictionary<int, int> { [2] = 1, [1] = 0 });

        var line = Assert.Single(_f.PreOrders.Items);
        Assert.Equal(2, line.MenuItemId);
        Assert.Equal(20m, line.UnitPrice);
    }

    [Fact]
    public async Task PreOrder_OnlyTheDinerWhoBookedCanChangeIt()
    {
        var r = _f.AddReservation(2, 2, Fixture.Tomorrow, userId: 10);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _f.Service.SavePreOrderAsync(
            r.Id, new UserContext(99, Roles.Diner, null), new Dictionary<int, int> { [1] = 1 }));
    }
}
