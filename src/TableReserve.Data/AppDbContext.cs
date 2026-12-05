using Microsoft.EntityFrameworkCore;
using TableReserve.Core.Entities;
using TableReserve.Core.Models;

namespace TableReserve.Data;

public class AppDbContext : DbContext
{
    public const string AuditTriggerName = "trg_Reservation_StatusAudit";

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<DiningTable> DiningTables => Set<DiningTable>();
    public DbSet<TimeSlot> TimeSlots => Set<TimeSlot>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<DietaryTag> DietaryTags => Set<DietaryTag>();
    public DbSet<PreOrder> PreOrders => Set<PreOrder>();
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<ReservationAudit> ReservationAudits => Set<ReservationAudit>();

    // Keyless types: results of the SQL view and the stored procedure (no tables behind them).
    public DbSet<ReservationSummary> ReservationSummaries => Set<ReservationSummary>();
    public DbSet<PeakHourRow> PeakHourRows => Set<PeakHourRow>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Restaurant>(e =>
        {
            e.Property(x => x.Name).IsRequired().HasMaxLength(120);
            e.Property(x => x.Cuisine).IsRequired().HasMaxLength(60);
            e.Property(x => x.Address).IsRequired().HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.HasIndex(x => x.Name);      // search columns
            e.HasIndex(x => x.Cuisine);
        });

        b.Entity<DiningTable>(e =>
        {
            e.Property(x => x.Label).IsRequired().HasMaxLength(20);
            e.HasIndex(x => new { x.RestaurantId, x.Label }).IsUnique();
            e.HasOne(x => x.Restaurant).WithMany(r => r.Tables)
                .HasForeignKey(x => x.RestaurantId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<TimeSlot>(e =>
        {
            e.HasIndex(x => new { x.RestaurantId, x.StartTime }).IsUnique();
            e.HasOne(x => x.Restaurant).WithMany(r => r.TimeSlots)
                .HasForeignKey(x => x.RestaurantId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Reservation>(e =>
        {
            // The audit trigger means EF must not use OUTPUT-clause updates on this table.
            e.ToTable(t => t.HasTrigger(AuditTriggerName));

            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.Status).HasConversion<int>();

            // Restrict everywhere: avoids SQL Server "multiple cascade paths" and keeps history safe.
            e.HasOne(x => x.Restaurant).WithMany(r => r.Reservations)
                .HasForeignKey(x => x.RestaurantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DiningTable).WithMany()
                .HasForeignKey(x => x.DiningTableId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.TimeSlot).WithMany()
                .HasForeignKey(x => x.TimeSlotId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AppUser).WithMany()
                .HasForeignKey(x => x.AppUserId).OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => x.Date);
            e.HasIndex(x => x.AppUserId);
            // Database-level guard against double booking (status 2 = Cancelled).
            e.HasIndex(x => new { x.DiningTableId, x.TimeSlotId, x.Date })
                .IsUnique().HasFilter("[Status] <> 2");
        });

        b.Entity<MenuItem>(e =>
        {
            e.Property(x => x.Name).IsRequired().HasMaxLength(120);
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.Price).HasPrecision(10, 2);
            e.HasIndex(x => x.Name);      // search column
            e.HasOne(x => x.Restaurant).WithMany(r => r.MenuItems)
                .HasForeignKey(x => x.RestaurantId).OnDelete(DeleteBehavior.Cascade);

            // Many-to-many: MenuItem <-> DietaryTag.
            e.HasMany(x => x.Tags).WithMany(t => t.MenuItems)
                .UsingEntity(j => j.ToTable("MenuItemDietaryTags"));
        });

        b.Entity<DietaryTag>(e =>
        {
            e.Property(x => x.Name).IsRequired().HasMaxLength(40);
            e.HasIndex(x => x.Name).IsUnique();
        });

        b.Entity<PreOrder>(e =>
        {
            e.Property(x => x.UnitPrice).HasPrecision(10, 2);
            e.HasIndex(x => new { x.ReservationId, x.MenuItemId }).IsUnique();
            e.HasOne(x => x.Reservation).WithMany(r => r.PreOrders)
                .HasForeignKey(x => x.ReservationId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.MenuItem).WithMany()
                .HasForeignKey(x => x.MenuItemId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<AppUser>(e =>
        {
            e.Property(x => x.Email).IsRequired().HasMaxLength(256);
            e.Property(x => x.FullName).IsRequired().HasMaxLength(120);
            e.Property(x => x.PasswordHash).IsRequired();
            e.Property(x => x.Role).IsRequired().HasMaxLength(20);
            e.HasIndex(x => x.Email).IsUnique();
            e.HasOne<Restaurant>().WithMany()
                .HasForeignKey(x => x.RestaurantId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ReservationAudit>(e => e.HasIndex(x => x.ReservationId));

        b.Entity<ReservationSummary>(e =>
        {
            e.HasNoKey().ToView("vw_ReservationSummary");
            e.Property(x => x.PreOrderTotal).HasPrecision(18, 2);
            e.Property(x => x.Status).HasConversion<int>();
        });

        b.Entity<PeakHourRow>().HasNoKey().ToView((string?)null);
    }
}
