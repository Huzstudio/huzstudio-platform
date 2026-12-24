using Npgsql;

namespace Huzstudio.Platform.Api;

/// <summary>Validates without echoing a connection string and bounds driver resources.</summary>
public static class OrganizationsConnectionPolicy
{
    public static string Validate(string? value, bool localDevelopment)
    {
        if (string.IsNullOrWhiteSpace(value)) { throw new ArgumentException("An explicit organization database connection is required."); }
        NpgsqlConnectionStringBuilder connection;
        try { connection = new(value); }
        catch (ArgumentException) { throw new ArgumentException("Organization database connection is invalid."); }
        if (string.IsNullOrWhiteSpace(connection.Host) || string.IsNullOrWhiteSpace(connection.Database) ||
            string.IsNullOrWhiteSpace(connection.Username) || string.IsNullOrWhiteSpace(connection.Password) ||
            (!localDevelopment && connection.SslMode != SslMode.VerifyFull))
        {
            throw new ArgumentException("Organization database connection requires explicit credentials and verified TLS outside Development.");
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
