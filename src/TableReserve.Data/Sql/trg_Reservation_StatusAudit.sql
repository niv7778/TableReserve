CREATE OR ALTER TRIGGER dbo.trg_Reservation_StatusAudit
ON dbo.Reservations
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- One audit row per reservation whose status actually changed.
    INSERT INTO dbo.ReservationAudits (ReservationId, OldStatus, NewStatus, ChangedAt)
    SELECT i.Id, d.[Status], i.[Status], SYSUTCDATETIME()
    FROM inserted i
    JOIN deleted d ON d.Id = i.Id
    WHERE i.[Status] <> d.[Status];
END;
