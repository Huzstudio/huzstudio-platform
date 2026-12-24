using Npgsql;

namespace Huzstudio.Platform.Identity.Tests;

internal static class ProfileLocationTestData
{
    internal const long CountryId = 1700000001;
    internal const long OtherCountryId = 1700000002;
    internal const long AdministrativeAreaId = 1700000003;
    internal const long OtherAdministrativeAreaId = 1700000004;
    internal const long AdministrativeDistrictId = 1700000005;
    internal const long OtherAdministrativeDistrictId = 1700000006;

    internal static async Task SeedAsync()
    {
        string? connection = Environment.GetEnvironmentVariable("PLATFORM_RUNTIME");
        if (connection is null) { Assert.Inconclusive("Run isolated identity verification."); }
        Guid snapshot = Guid.Parse("29000000-0000-0000-0000-000000000001");
        await using var sql = new NpgsqlConnection(connection); await sql.OpenAsync();
        await using var seed = new NpgsqlCommand("""
            INSERT INTO "LocationDatasets" ("Id","Sha256","ImportedAt","Manifest","Count","SnapshotId") VALUES (1,'synthetic',now(),'{}',6,@snapshot) ON CONFLICT ("Id") DO NOTHING;
            INSERT INTO "Locations" ("Id","Name","AsciiName","SearchName","CountryCode","ContinentCode","Kind","Level","ParentId","Ancestors","Latitude","Longitude","SourceModified","ParentIncomplete","Disabled","SourcePresent","SnapshotId","Version") VALUES
            (1700000001,'Test Country','Test Country','TEST COUNTRY','ZZ','EU','country',0,NULL,ARRAY[]::bigint[],NULL,NULL,NULL,false,false,true,@snapshot,@snapshot),
            (1700000002,'Other Country','Other Country','OTHER COUNTRY','YY','EU','country',0,NULL,ARRAY[]::bigint[],NULL,NULL,NULL,false,false,true,@snapshot,@snapshot),
            (1700000003,'Test Region','Test Region','TEST REGION','ZZ','EU','administrative',1,1700000001,ARRAY[1700000001]::bigint[],NULL,NULL,NULL,false,false,true,@snapshot,@snapshot),
            (1700000004,'Other Region','Other Region','OTHER REGION','YY','EU','administrative',1,1700000002,ARRAY[1700000002]::bigint[],NULL,NULL,NULL,false,false,true,@snapshot,@snapshot),
            (1700000005,'Test District','Test District','TEST DISTRICT','ZZ','EU','administrative',2,1700000003,ARRAY[1700000001,1700000003]::bigint[],NULL,NULL,NULL,false,false,true,@snapshot,@snapshot),
            (1700000006,'Other District','Other District','OTHER DISTRICT','YY','EU','administrative',2,1700000004,ARRAY[1700000002,1700000004]::bigint[],NULL,NULL,NULL,false,false,true,@snapshot,@snapshot)
            ON CONFLICT ("Id") DO NOTHING;
            """, sql);
        seed.Parameters.AddWithValue("snapshot", snapshot);
        await seed.ExecuteNonQueryAsync();
    }
}
