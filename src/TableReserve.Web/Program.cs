using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TableReserve.Core.Entities;
using TableReserve.Core.Interfaces;
using TableReserve.Core.Services;
using TableReserve.Data;
using TableReserve.Web.Filters;
using TableReserve.Web.Infrastructure;
using TableReserve.Web.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

// --- MVC, filters, custom route constraint -------------------------------------------------
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<LogActionFilter>();
    options.Filters.Add<BookingExceptionFilter>();
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

    // Non-nullable reference properties (e.g. SelectedTagIds, AllTags) are not "required" unless marked [Required].
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});
builder.Services.AddRouting(options =>
    options.ConstraintMap["partysize"] = typeof(PartySizeRouteConstraint));

// --- Data + dependency injection ------------------------------------------------------------
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IReportRepository, ReportRepository>();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddScoped<IMenuService, MenuService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddSingleton<ICsvExportService, CsvExportService>();

// ReservationService raises an event; the kitchen notifier subscribes to it here.
builder.Services.AddScoped<KitchenNotifier>();
builder.Services.AddScoped<IReservationService>(sp =>
{
    var service = ActivatorUtilities.CreateInstance<ReservationService>(sp);
    service.ReservationConfirmed += sp.GetRequiredService<KitchenNotifier>().OnReservationConfirmed;
    return service;
});

// --- Cookie authentication + session state --------------------------------------------------
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

if (builder.Configuration.GetValue("Database:AutoInitialize", true))
{
    using var scope = app.Services.CreateScope();
    await DatabaseInitializer.InitializeAsync(
        scope.ServiceProvider.GetRequiredService<AppDbContext>(),
        scope.ServiceProvider.GetRequiredService<IPasswordHasher<AppUser>>(),
        builder.Configuration.GetValue("Database:Seed", true));
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// Custom conventional route: /menu/3 -> Menu/Index?restaurantId=3 (int constraint).
app.MapControllerRoute(
    name: "restaurant-menu",
    pattern: "menu/{restaurantId:int}",
    defaults: new { controller = "Menu", action = "Index" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
