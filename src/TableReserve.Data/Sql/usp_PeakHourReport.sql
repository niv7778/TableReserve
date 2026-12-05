CREATE OR ALTER PROCEDURE dbo.usp_PeakHourReport
    @RestaurantId INT = NULL,
    @From DATE,
    @To DATE
AS
BEGIN
    SET NOCOUNT ON;

    -- Busiest slots first. Cancelled reservations (Status = 2) are ignored.
    SELECT
        ts.StartTime       AS SlotStart,
        COUNT(*)           AS Reservations,
        CAST(SUM(r.PartySize) AS INT) AS Covers
    FROM dbo.Reservations r
    JOIN dbo.TimeSlots ts ON ts.Id = r.TimeSlotId
    WHERE r.[Status] <> 2
      AND r.[Date] BETWEEN @From AND @To
      AND (@RestaurantId IS NULL OR r.RestaurantId = @RestaurantId)
    GROUP BY ts.StartTime
    ORDER BY COUNT(*) DESC, ts.StartTime;
END;
