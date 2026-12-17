# PlatformSync

Console app (.NET 8, EF Core 8, SQL Server LocalDB, Code First).

## Run
    dotnet tool install --global dotnet-ef        # once
    dotnet restore
    dotnet ef migrations add InitialCreate
    dotnet run                # sync GetPlatformWellActual
    dotnet run -- dummy       # sync GetPlatformWellDummy (tests missing/extra keys)

The app applies migrations on startup (creates PlatformSyncDb on (localdb)\MSSQLLocalDB).
Adjust endpoint paths in appsettings.json if swagger shows different ones.
