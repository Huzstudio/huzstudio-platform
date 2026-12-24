using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Npgsql;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class LocationIntegrationTests
{
    [TestMethod]
    public async Task LocationCatalogFiltersProtectsWritesAndHidesDescendantsOfDisabledAncestors()
    {
        string? address = Environment.GetEnvironmentVariable("PLATFORM_BASE_URL"), connection = Environment.GetEnvironmentVariable("PLATFORM_RUNTIME");
        if (address is null || connection is null) { Assert.Inconclusive("Run isolated identity verification."); }
        Guid version = Guid.NewGuid();
        await using var sql = new NpgsqlConnection(connection); await sql.OpenAsync();
        await using (var seed = new NpgsqlCommand("""
            INSERT INTO "LocationDatasets" ("Id","Sha256","ImportedAt","Manifest","Count","SnapshotId") VALUES (1,'synthetic',now(),@manifest,3,@version) ON CONFLICT ("Id") DO NOTHING;
            INSERT INTO "Locations" ("Id","Name","AsciiName","SearchName","CountryCode","ContinentCode","Kind","Level","ParentId","Ancestors","Latitude","Longitude","SourceModified","ParentIncomplete","Disabled","SourcePresent","SnapshotId","Version") VALUES
            (1900000001,'Synthetic Country','Synthetic Country','SYNTHETIC COUNTRY','ZZ','EU','country',0,NULL,ARRAY[]::bigint[],NULL,NULL,NULL,false,false,true,@version,@version),
            (1900000002,'Synthetic Region','Synthetic Region','SYNTHETIC REGION','ZZ','EU','administrative',1,1900000001,ARRAY[1900000001]::bigint[],41,29,'2026-01-01',false,false,true,@version,@version),
            (1900000003,'Synthetic Town','Synthetic Town','SYNTHETIC TOWN','ZZ','EU','locality',5,1900000002,ARRAY[1900000001,1900000002]::bigint[],41,29,'2026-01-01',false,false,true,@version,@version);
            """, sql))
        {
            seed.Parameters.AddWithValue("version", version);
            seed.Parameters.AddWithValue("manifest", "{\"counts\":{\"country\":1,\"administrative\":1,\"locality\":1,\"incompleteParents\":0},\"scope\":\"Synthetic isolated test only\",\"downloadedAt\":\"2026-01-01T00:00:00Z\"}");
            await seed.ExecuteNonQueryAsync();
        }
        using var client = new HttpClient { BaseAddress = new Uri(address) };
        using var source = await client.GetAsync("/locations/v1/source"); Assert.AreEqual(HttpStatusCode.OK, source.StatusCode);
        using var children = await client.GetAsync("/locations/v1/entries?parentId=1900000002");
        var page = await children.Content.ReadFromJsonAsync<JsonElement>(); Assert.AreEqual(1, page.GetProperty("items").GetArrayLength());
        using var countrySearch = await client.GetAsync("/locations/v1/entries?kind=country&q=Synthetic"); Assert.AreEqual(HttpStatusCode.OK, countrySearch.StatusCode);
        using var searched = await client.GetAsync("/locations/v1/entries?country=ZZ&kind=locality&q=Synthetic&pageSize=1");
        Assert.AreEqual(HttpStatusCode.OK, searched.StatusCode);
        foreach (string query in new[] { "q=Sy", "pageSize=101", "after=-1", "kind=other", "country=ZZ&country=TR", "parentId=bad", "extra=1" })
        {
            using var invalid = await client.GetAsync("/locations/v1/entries?" + query); Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode);
        }
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        string path = "/admin/v1/locations/entries/1900000002";
        string etag = await root.ETagAsync(path);
        using var missing = await root.WriteAsync(HttpMethod.Put, path + "/status", new { disabled = true }, null); Assert.AreEqual(428, (int)missing.StatusCode);
        using var denied = await client.PutAsJsonAsync("/internal/admin/v1/locations/entries/1900000002/status", new { disabled = true }); Assert.AreEqual(HttpStatusCode.Unauthorized, denied.StatusCode);
        using var changed = await root.WriteAsync(HttpMethod.Put, path + "/status", new { disabled = true }, etag); Assert.AreEqual(HttpStatusCode.NoContent, changed.StatusCode);
        using var hidden = await client.GetAsync("/locations/v1/entries/1900000003"); Assert.AreEqual(HttpStatusCode.NotFound, hidden.StatusCode);
        using var stale = await root.WriteAsync(HttpMethod.Put, path + "/status", new { disabled = false }, etag); Assert.AreEqual(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        using var viewer = new AdminAuthFixture(); await root.InviteAsync(viewer, "00000000-0000-0000-0000-000000000002"); await viewer.AcceptAsync(); await viewer.LoginAsync();
        using var forbidden = await viewer.Client.GetAsync(path); Assert.AreEqual(HttpStatusCode.Forbidden, forbidden.StatusCode);
        using var restored = await root.WriteAsync(HttpMethod.Put, path + "/status", new { disabled = false }, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, restored.StatusCode);
        using var visible = await client.GetAsync("/locations/v1/entries/1900000003"); Assert.AreEqual(HttpStatusCode.OK, visible.StatusCode);
    }
}
