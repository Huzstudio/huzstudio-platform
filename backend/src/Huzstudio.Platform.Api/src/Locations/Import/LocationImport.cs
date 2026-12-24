using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace Huzstudio.Platform.Api;

internal static class LocationImport
{
    internal static async Task<int> RunAsync(OrganizationsDbContext database, string directory)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(20)); var token = deadline.Token;
        string root = Path.GetFullPath(directory), manifestPath = Path.Combine(root, "manifest.json"), dataPath = Path.Combine(root, "locations.tsv");
        if (new FileInfo(dataPath).Length > 4_000_000_000 || new FileInfo(manifestPath).Length > 16384) { throw new InvalidOperationException("Location snapshot exceeds size budget."); }
        string manifest = await File.ReadAllTextAsync(manifestPath, token);
        using var metadata = JsonDocument.Parse(manifest);
        if (metadata.RootElement.GetProperty("format").GetInt32() != 1 || metadata.RootElement.GetProperty("source").GetString() != "GeoNames"
            || metadata.RootElement.GetProperty("license").GetString() != "https://creativecommons.org/licenses/by/4.0/") { throw new InvalidOperationException("Unsupported location snapshot contract."); }
        await using var input = File.OpenRead(dataPath);
        string checksum = Convert.ToHexString(await SHA256.HashDataAsync(input, token)).ToLowerInvariant();
        if (checksum != metadata.RootElement.GetProperty("catalogSha256").GetString()) { throw new InvalidOperationException("Location snapshot checksum mismatch."); }
        if (await database.LocationDatasets.AnyAsync(row => row.Id == 1 && row.Sha256 == checksum, token)) { Console.WriteLine("Location snapshot already imported."); return 0; }
        var connection = (NpgsqlConnection)database.Database.GetDbConnection(); await connection.OpenAsync(token);
        await using var transaction = await connection.BeginTransactionAsync(token);
        async Task Execute(string sql)
        {
            await using var command = new NpgsqlCommand(sql, connection, transaction) { CommandTimeout = 900 };
            await command.ExecuteNonQueryAsync(token);
        }
        await Execute("SELECT pg_advisory_xact_lock(719946283); CREATE TEMP TABLE location_stage (LIKE \"Locations\" INCLUDING DEFAULTS) ON COMMIT DROP;");
        input.Position = 0; using var reader = new StreamReader(input); Guid snapshot = Guid.NewGuid(); long count = 0;
        await using (var writer = await connection.BeginBinaryImportAsync("COPY location_stage (\"Id\",\"Name\",\"AsciiName\",\"SearchName\",\"CountryCode\",\"ContinentCode\",\"Kind\",\"Level\",\"ParentId\",\"Ancestors\",\"Latitude\",\"Longitude\",\"SourceModified\",\"ParentIncomplete\",\"Disabled\",\"SourcePresent\",\"SnapshotId\",\"Version\") FROM STDIN (FORMAT BINARY)", token))
        {
            while (await reader.ReadLineAsync(token) is { } line)
            {
                if (line.Length > 4096) { throw new InvalidOperationException("Location row exceeds size budget."); }
                string[] fields = line.Split('\t');
                if (fields.Length != 13 || fields[1].Length is < 1 or > 200 || fields[2].Length > 200 || fields[3].Length != 2 || fields[4].Length > 2
                    || fields[5] is not ("country" or "administrative" or "locality")) { throw new InvalidOperationException("Invalid location row."); }
                long id = long.Parse(fields[0], CultureInfo.InvariantCulture); int level = int.Parse(fields[6], CultureInfo.InvariantCulture);
                long? parent = fields[7].Length == 0 ? null : long.Parse(fields[7], CultureInfo.InvariantCulture);
                long[] ancestors = fields[8].Length == 0 ? [] : fields[8].Split(',').Select(value => long.Parse(value, CultureInfo.InvariantCulture)).ToArray();
                double? latitude = fields[9].Length == 0 ? null : double.Parse(fields[9], CultureInfo.InvariantCulture), longitude = fields[10].Length == 0 ? null : double.Parse(fields[10], CultureInfo.InvariantCulture);
                if (id <= 0 || id > int.MaxValue || fields[1].Any(char.IsControl) || fields[2].Any(char.IsControl)
                    || fields[3].Any(value => !char.IsAsciiLetterUpper(value)) || fields[12] is not ("" or "0" or "1")
                    || fields[5] == "administrative" && level is not (1 or 2 or 3 or 4) || fields[5] == "locality" && level != 5
                    || level is < 0 or > 5 || ancestors.Length > 5 || ancestors.Contains(id) || latitude is < -90 or > 90 || longitude is < -180 or > 180
                    || latitude is not null && !double.IsFinite(latitude.Value) || longitude is not null && !double.IsFinite(longitude.Value)
                    || fields[5] == "country" && (parent is not null || ancestors.Length != 0 || level != 0)
                    || fields[5] != "country" && (parent is null || ancestors.Length == 0 || ancestors[^1] != parent)) { throw new InvalidOperationException("Invalid location hierarchy or coordinate."); }
                await writer.StartRowAsync(token);
                await writer.WriteAsync(id, NpgsqlDbType.Bigint, token); await writer.WriteAsync(fields[1], NpgsqlDbType.Varchar, token);
                await writer.WriteAsync(fields[2], NpgsqlDbType.Varchar, token); await writer.WriteAsync(fields[1].ToUpperInvariant(), NpgsqlDbType.Varchar, token);
                await writer.WriteAsync(fields[3], NpgsqlDbType.Varchar, token); await writer.WriteAsync(fields[4], NpgsqlDbType.Varchar, token);
                await writer.WriteAsync(fields[5], NpgsqlDbType.Varchar, token); await writer.WriteAsync(level, NpgsqlDbType.Integer, token);
                if (parent is null) { await writer.WriteNullAsync(token); } else { await writer.WriteAsync(parent.Value, NpgsqlDbType.Bigint, token); }
                await writer.WriteAsync(ancestors, NpgsqlDbType.Array | NpgsqlDbType.Bigint, token);
                if (latitude is null) { await writer.WriteNullAsync(token); } else { await writer.WriteAsync(latitude.Value, NpgsqlDbType.Double, token); }
                if (longitude is null) { await writer.WriteNullAsync(token); } else { await writer.WriteAsync(longitude.Value, NpgsqlDbType.Double, token); }
                if (fields[11].Length == 0) { await writer.WriteNullAsync(token); } else { await writer.WriteAsync(DateOnly.ParseExact(fields[11], "yyyy-MM-dd", CultureInfo.InvariantCulture), NpgsqlDbType.Date, token); }
                await writer.WriteAsync(fields[12] == "1", NpgsqlDbType.Boolean, token); await writer.WriteAsync(false, NpgsqlDbType.Boolean, token);
                await writer.WriteAsync(true, NpgsqlDbType.Boolean, token); await writer.WriteAsync(snapshot, NpgsqlDbType.Uuid, token); await writer.WriteAsync(snapshot, NpgsqlDbType.Uuid, token);
                if (++count > 10_000_000) { throw new InvalidOperationException("Location count exceeds budget."); }
            }
            await writer.CompleteAsync(token);
        }
        long expected = metadata.RootElement.GetProperty("counts").GetProperty("country").GetInt64()
            + metadata.RootElement.GetProperty("counts").GetProperty("administrative").GetInt64() + metadata.RootElement.GetProperty("counts").GetProperty("locality").GetInt64();
        if (count < 1 || count != expected) { throw new InvalidOperationException("Location snapshot count mismatch."); }
        await Execute("ALTER TABLE location_stage ADD PRIMARY KEY (\"Id\"); ANALYZE location_stage;");
        await using (var validation = new NpgsqlCommand("SELECT EXISTS (SELECT 1 FROM location_stage c LEFT JOIN location_stage p ON p.\"Id\"=c.\"ParentId\" WHERE c.\"ParentId\" IS NOT NULL AND (p.\"Id\" IS NULL OR p.\"CountryCode\"<>c.\"CountryCode\" OR p.\"Level\">=c.\"Level\"))", connection, transaction) { CommandTimeout = 900 })
        { if (await validation.ExecuteScalarAsync(token) is true) { throw new InvalidOperationException("Location parent consistency check failed."); } }
        await Execute("INSERT INTO \"Locations\" SELECT * FROM location_stage ON CONFLICT (\"Id\") DO UPDATE SET \"Name\"=EXCLUDED.\"Name\",\"AsciiName\"=EXCLUDED.\"AsciiName\",\"SearchName\"=EXCLUDED.\"SearchName\",\"CountryCode\"=EXCLUDED.\"CountryCode\",\"ContinentCode\"=EXCLUDED.\"ContinentCode\",\"Kind\"=EXCLUDED.\"Kind\",\"Level\"=EXCLUDED.\"Level\",\"ParentId\"=EXCLUDED.\"ParentId\",\"Ancestors\"=EXCLUDED.\"Ancestors\",\"Latitude\"=EXCLUDED.\"Latitude\",\"Longitude\"=EXCLUDED.\"Longitude\",\"SourceModified\"=EXCLUDED.\"SourceModified\",\"ParentIncomplete\"=EXCLUDED.\"ParentIncomplete\",\"SourcePresent\"=true,\"SnapshotId\"=EXCLUDED.\"SnapshotId\",\"Version\"=EXCLUDED.\"Version\" WHERE (\"Locations\".\"Name\",\"Locations\".\"AsciiName\",\"Locations\".\"SearchName\",\"Locations\".\"CountryCode\",\"Locations\".\"ContinentCode\",\"Locations\".\"Kind\",\"Locations\".\"Level\",\"Locations\".\"ParentId\",\"Locations\".\"Ancestors\",\"Locations\".\"Latitude\",\"Locations\".\"Longitude\",\"Locations\".\"SourceModified\",\"Locations\".\"ParentIncomplete\",\"Locations\".\"SourcePresent\") IS DISTINCT FROM (EXCLUDED.\"Name\",EXCLUDED.\"AsciiName\",EXCLUDED.\"SearchName\",EXCLUDED.\"CountryCode\",EXCLUDED.\"ContinentCode\",EXCLUDED.\"Kind\",EXCLUDED.\"Level\",EXCLUDED.\"ParentId\",EXCLUDED.\"Ancestors\",EXCLUDED.\"Latitude\",EXCLUDED.\"Longitude\",EXCLUDED.\"SourceModified\",EXCLUDED.\"ParentIncomplete\",EXCLUDED.\"SourcePresent\");");
        await using (var missing = new NpgsqlCommand("UPDATE \"Locations\" SET \"SourcePresent\"=false,\"Version\"=@snapshot WHERE \"SourcePresent\" AND NOT EXISTS (SELECT 1 FROM location_stage s WHERE s.\"Id\"=\"Locations\".\"Id\")", connection, transaction) { CommandTimeout = 900 })
        { missing.Parameters.AddWithValue("snapshot", snapshot); await missing.ExecuteNonQueryAsync(token); }
        await using (var publish = new NpgsqlCommand("INSERT INTO \"LocationDatasets\" (\"Id\",\"Sha256\",\"ImportedAt\",\"Manifest\",\"Count\",\"SnapshotId\") VALUES (1,@hash,@at,@manifest,@count,@snapshot) ON CONFLICT (\"Id\") DO UPDATE SET \"Sha256\"=@hash,\"ImportedAt\"=@at,\"Manifest\"=@manifest,\"Count\"=@count,\"SnapshotId\"=@snapshot", connection, transaction))
        {
            publish.Parameters.AddWithValue("hash", checksum); publish.Parameters.AddWithValue("at", DateTimeOffset.UtcNow); publish.Parameters.AddWithValue("manifest", manifest);
            publish.Parameters.AddWithValue("count", count); publish.Parameters.AddWithValue("snapshot", snapshot); await publish.ExecuteNonQueryAsync(token);
        }
        await using (var audit = new NpgsqlCommand("INSERT INTO \"Audit\" (\"Id\",\"ActorId\",\"Action\",\"TargetId\",\"OccurredAt\") VALUES (@id,'operator-cli','location_snapshot_imported',@target,now())", connection, transaction))
        {
            audit.Parameters.AddWithValue("id", Guid.NewGuid()); audit.Parameters.AddWithValue("target", snapshot.ToString("N")); await audit.ExecuteNonQueryAsync(token);
        }
        await Execute("ANALYZE \"Locations\";"); await transaction.CommitAsync(token);
        Console.WriteLine($"GeoNames location snapshot imported atomically: {count} records."); return 0;
    }
}
