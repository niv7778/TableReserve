using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TableReserve.Data;

/// <summary>Lets `dotnet ef` build the context without starting the web app.</summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public const string DefaultConnection =
        "Server=localhost,1433;Database=TableReserve;User Id=sa;Password=Your_strong_Passw0rd!;TrustServerCertificate=True";

    public AppDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("TABLERESERVE_CONNECTION") ?? DefaultConnection;
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options;
        return new AppDbContext(options);
    }
}
