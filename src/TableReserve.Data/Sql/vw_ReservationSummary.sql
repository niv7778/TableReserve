CREATE OR ALTER VIEW dbo.vw_ReservationSummary
AS
SELECT
    r.Id            AS ReservationId,
    rest.Id         AS RestaurantId,
    rest.Name       AS RestaurantName,
    t.Label         AS TableLabel,
    ts.StartTime    AS StartTime,
    r.[Date]        AS [Date],
    r.PartySize     AS PartySize,
    r.[Status]      AS [Status],
    u.FullName      AS DinerName,
    CAST(ISNULL((SELECT SUM(p.Quantity * p.UnitPrice)
                 FROM dbo.PreOrders p
                 WHERE p.ReservationId = r.Id), 0) AS DECIMAL(18, 2)) AS PreOrderTotal
FROM dbo.Reservations r
JOIN dbo.Restaurants  rest ON rest.Id = r.RestaurantId
JOIN dbo.DiningTables t    ON t.Id    = r.DiningTableId
JOIN dbo.TimeSlots    ts   ON ts.Id   = r.TimeSlotId
JOIN dbo.AppUsers     u    ON u.Id    = r.AppUserId;
