using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace Huzstudio.AspNetCore;

internal static class JsonAcceptance
{
    internal static bool Allows(HttpContext context, bool problem)
    {
        string[] raw = context.Request.Headers.Accept.ToArray()!;
        if (raw.Length == 0 || raw.All(string.IsNullOrWhiteSpace))
        {
            return true;
        }
        if (!MediaTypeHeaderValue.TryParseList(raw, out IList<MediaTypeHeaderValue>? values))
        {
            return false;
        }

        double? json = Quality(values, "application/json");
        double? problemJson = Quality(values, "application/problem+json");
        // An explicit rejection of problem+json takes precedence over the JSON alias.
        return problem ? (problemJson ?? json ?? 0) > 0 : (json ?? 0) > 0;
    }

    private static double? Quality(IList<MediaTypeHeaderValue> values, string supported)
    {
        int bestSpecificity = -1;
        double? quality = null;
        foreach (MediaTypeHeaderValue value in values)
        {
            string mediaType = value.MediaType.ToString();
            int specificity = string.Equals(mediaType, supported, StringComparison.OrdinalIgnoreCase) ? 2
                : string.Equals(mediaType, "application/*", StringComparison.OrdinalIgnoreCase) ? 1
                : mediaType == "*/*" ? 0 : -1;
            if (specificity > bestSpecificity)
            {
                bestSpecificity = specificity;
                quality = value.Quality ?? 1;
            }
            else if (specificity >= 0 && specificity == bestSpecificity)
            {
                quality = Math.Max(quality ?? 0, value.Quality ?? 1);
            }
        }
        return quality;
    }
}
