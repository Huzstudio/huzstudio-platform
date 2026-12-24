using Npgsql;

namespace Huzstudio.Platform.Identity.Hosting;

/// <summary>Validates without echoing a connection string and bounds driver resources.</summary>
public static class IdentityConnectionPolicy
{
    public static string Validate(string? value, bool localDevelopment)
    {
        if (string.IsNullOrWhiteSpace(value)) { throw new ArgumentException("An explicit identity database connection is required."); }
        NpgsqlConnectionStringBuilder connection;
        try { connection = new(value); }
        catch (ArgumentException) { throw new ArgumentException("Identity database connection is invalid."); }
        if (string.IsNullOrWhiteSpace(connection.Host) || string.IsNullOrWhiteSpace(connection.Database) ||
            string.IsNullOrWhiteSpace(connection.Username) || string.IsNullOrWhiteSpace(connection.Password) ||
            (!localDevelopment && connection.SslMode != SslMode.VerifyFull))
        {
            throw new ArgumentException("Identity database connection requires explicit credentials and verified TLS outside Development.");
        }
        connection.MaxPoolSize = 10;
        connection.MinPoolSize = 0;
        connection.Timeout = 3;
        connection.CommandTimeout = 5;
        connection.IncludeErrorDetail = false;
        connection.LogParameters = false;
        return connection.ConnectionString;
    }
}
