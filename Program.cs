using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PlatformSync;
using PlatformSync.Services;

// Usage: dotnet run            -> GetPlatformWellActual
//        dotnet run -- dummy   -> GetPlatformWellDummy
var useDummy = args.Any(a => a.Equals("dummy", StringComparison.OrdinalIgnoreCase));

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json")
    .Build();

var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlServer(config.GetConnectionString("Default"))
    .Options;

try
{
    await using var db = new AppDbContext(options);
    await db.Database.MigrateAsync();          // creates DB / applies Code First migrations

    var api = new ApiClient(new HttpClient(), config.GetSection("Api").Get<ApiSettings>()!);

    Console.WriteLine("Logging in...");
    var token = await api.LoginAsync();

    Console.WriteLine(useDummy ? "Fetching dummy data..." : "Fetching actual data...");
    var data = await api.GetPlatformWellAsync(token, useDummy);

    var (p, w) = await new SyncService(db).SyncAsync(data);
    Console.WriteLine($"Sync complete: {p} platform(s), {w} well(s) processed.");
}
catch (Exception ex)
{
    Console.WriteLine($"Sync failed: {ex.Message}");
    return 1;
}
return 0;
