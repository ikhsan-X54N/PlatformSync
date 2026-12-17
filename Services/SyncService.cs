using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using PlatformSync.Models;

namespace PlatformSync.Services;

public class SyncService
{
    private readonly AppDbContext _db;
    public SyncService(AppDbContext db) => _db = db;

    public async Task<(int platforms, int wells)> SyncAsync(JsonNode? root)
    {
        if (root is not JsonArray platformNodes)
        {
            Console.WriteLine("Unexpected payload: expected a JSON array of platforms.");
            return (0, 0);
        }

        var existingPlatforms = await _db.Platforms.ToDictionaryAsync(p => p.Id);
        var existingWells = await _db.Wells.ToDictionaryAsync(w => w.Id);
        int pCount = 0, wCount = 0;

        foreach (var pNode in platformNodes.OfType<JsonObject>())
        {
            var pid = GetInt(pNode, "id");
            if (pid is null) { Console.WriteLine("Skipping platform without id."); continue; }

            if (!existingPlatforms.TryGetValue(pid.Value, out var platform))
            {
                platform = new Platform { Id = pid.Value };
                _db.Platforms.Add(platform);
                existingPlatforms[pid.Value] = platform;
            }
            ApplyCommon(pNode, platform);
            pCount++;

            // Wells are nested under "well" (accept "wells" too).
            var wellArray = (Find(pNode, "well") ?? Find(pNode, "wells")) as JsonArray;
            if (wellArray is null) continue;

            foreach (var wNode in wellArray.OfType<JsonObject>())
            {
                var wid = GetInt(wNode, "id");
                if (wid is null) { Console.WriteLine($"Skipping well without id (platform {pid})."); continue; }

                if (!existingWells.TryGetValue(wid.Value, out var well))
                {
                    well = new Well { Id = wid.Value };
                    _db.Wells.Add(well);
                    existingWells[wid.Value] = well;
                }
                well.PlatformId = GetInt(wNode, "platformId") ?? pid.Value;
                well.Platform = platform;
                ApplyCommon(wNode, well);
                wCount++;
            }
        }

        await _db.SaveChangesAsync();
        return (pCount, wCount);
    }

    // Only overwrite a column when the key is present, so missing keys never wipe data.
    private static void ApplyCommon(JsonObject n, Platform e)
    {
        if (Find(n, "uniqueName") is { } u) e.UniqueName = Str(u);
        if (Find(n, "latitude") is { } la) e.Latitude = Dbl(la);
        if (Find(n, "longitude") is { } lo) e.Longitude = Dbl(lo);
        if (Find(n, "createdAt") is { } c) e.CreatedAt = Dt(c);
        if (Find(n, "updatedAt") is { } up) e.UpdatedAt = Dt(up);
    }

    private static void ApplyCommon(JsonObject n, Well e)
    {
        if (Find(n, "uniqueName") is { } u) e.UniqueName = Str(u);
        if (Find(n, "latitude") is { } la) e.Latitude = Dbl(la);
        if (Find(n, "longitude") is { } lo) e.Longitude = Dbl(lo);
        if (Find(n, "createdAt") is { } c) e.CreatedAt = Dt(c);
        if (Find(n, "updatedAt") is { } up) e.UpdatedAt = Dt(up);
    }

    // Case-insensitive key lookup; returns null when the key is absent.
    private static JsonNode? Find(JsonObject o, string key) =>
        o.FirstOrDefault(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase)).Value;

    private static int? GetInt(JsonObject o, string key)
    {
        var n = Find(o, key);
        return n is JsonValue v && int.TryParse(v.ToString(), out var i) ? i : null;
    }

    private static string? Str(JsonNode n) => n is JsonValue ? n.ToString() : null;

    private static double? Dbl(JsonNode n) =>
        n is JsonValue v && double.TryParse(v.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;

    private static DateTime? Dt(JsonNode n) =>
        n is JsonValue v && DateTime.TryParse(v.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? d : null;
}
