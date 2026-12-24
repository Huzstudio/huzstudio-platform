using Huzstudio.Platform.Identity.AdminApi;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
public sealed class OperationsSelectionTests
{
    [TestMethod]
    public void RejectsUnboundedTimeArbitraryUrlsQueriesAndDuplicateParameters()
    {
        foreach (var extra in new Dictionary<string, string> { { "window", "365d" }, { "url", "https://untrusted.invalid" }, { "query", "up" }, { "view", "raw" }, { "level", "fatal" }, { "search", new string('a', 101) } })
        {
            var query = new Dictionary<string, StringValues> { { "service", "huzstudio-platform-api" }, { extra.Key, extra.Value } };
            Assert.IsNull(OperationsSelection.Parse(new QueryCollection(query)));
        }
        Assert.IsNull(OperationsSelection.Parse(new QueryCollection(new Dictionary<string, StringValues> { { "service", new StringValues(new[] { "huzstudio-platform-api", "huzstudio-identity-admin" }) } })));
    }
    [TestMethod]
    public void SearchIsQuotedAsLiteralAndQueriesDoNotContainRawRequestRoutes()
    {
        var selection = new OperationsSelection("huzstudio-platform-api", 15, "traffic", "warning", "\"} |= \"private");
        string query = OperationsQueries.Logs(selection);
        Assert.IsTrue(query.Contains("severity_text=\"Warning\"", StringComparison.Ordinal));
        Assert.IsTrue(query.EndsWith(System.Text.Json.JsonSerializer.Serialize(selection.Search), StringComparison.Ordinal));
        foreach (string view in new[] { "traffic", "database", "resources" })
        {
            string expression = OperationsQueries.Metrics(selection with { View = view });
            Assert.IsTrue(expression.Contains("panel_metric", StringComparison.Ordinal));
            Assert.IsFalse(expression.Contains(selection.Search, StringComparison.Ordinal));
        }
    }
}
