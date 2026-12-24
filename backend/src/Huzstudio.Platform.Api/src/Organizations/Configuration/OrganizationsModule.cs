using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Huzstudio.Platform.Hosting;

namespace Huzstudio.Platform.Api;

internal static class OrganizationsModule
{
    internal static bool AddOrganizations(this WebApplicationBuilder builder, bool migration)
    {
        string? connection = builder.Configuration[migration ? "Organizations:MigrationConnectionString" : "Organizations:RuntimeConnectionString"];
        if (string.IsNullOrWhiteSpace(connection) && !migration) { return false; }
        connection = OrganizationsConnectionPolicy.Validate(connection, builder.Environment.IsDevelopment());
        if (!migration)
        {
            builder.AddDatabaseOperationalTelemetry(provider => provider.GetRequiredService<OrganizationsDbContext>().Database.GetDbConnection());
            if (builder.Environment.IsDevelopment())
            {
                builder.Services.AddOpenApi("products", options => options.ShouldInclude = description => description.RelativePath?.StartsWith("internal/products/", StringComparison.Ordinal) == true);
            }
            builder.Services.AddScoped<OrganizationManagementService>();
            builder.Services.AddScoped<PlatformControlService>();
            builder.Services.AddSingleton(new DineProductServiceKey(builder.Configuration["ProductAccess:DineServiceKey"]));
            string directory = builder.Configuration["Organizations:KeyDirectory"] ?? throw new InvalidOperationException("Organization private key directory is required.");
            if (!Path.IsPathFullyQualified(directory) || OperatingSystem.IsWindows()) { throw new InvalidOperationException("A private absolute organization key directory is required."); }
            Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            if ((File.GetUnixFileMode(directory) & (UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute)) != 0 || new DirectoryInfo(directory).LinkTarget is not null) { throw new InvalidOperationException("Organization key directory must be private."); }
            var keys = builder.Services.AddDataProtection().SetApplicationName("Huzstudio.Organizations").PersistKeysToFileSystem(new DirectoryInfo(directory));
            if (!builder.Environment.IsDevelopment())
            {
                string? certificate = builder.Configuration["Organizations:ProtectionCertificatePath"];
                if (string.IsNullOrWhiteSpace(certificate) || !Path.IsPathFullyQualified(certificate) || !File.Exists(certificate) || new FileInfo(certificate).LinkTarget is not null
                    || (File.GetUnixFileMode(certificate) & ~(UnixFileMode.UserRead | UnixFileMode.UserWrite)) != 0) { throw new InvalidOperationException("Organization key protection certificate is required."); }
                var pfx = System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadPkcs12FromFile(certificate, builder.Configuration["Organizations:ProtectionCertificatePassword"]);
                if (!pfx.HasPrivateKey || pfx.NotAfter.ToUniversalTime() <= DateTime.UtcNow || pfx.NotBefore.ToUniversalTime() > DateTime.UtcNow) { throw new InvalidOperationException("A valid organization protection certificate is required."); }
                keys.ProtectKeysWithCertificate(pfx);
            }
            builder.Services.AddHostedService<OrganizationRetentionWorker>();
        }
        builder.Services.AddDbContext<OrganizationsDbContext>(options => options.UseNpgsql(connection));
        builder.Services.AddHealthChecks().AddCheck<OrganizationsHealthCheck>("organizations_database", tags: ["ready"]);
        builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None); builder.Logging.AddFilter("Npgsql", LogLevel.None);
        if (!migration)
        {
            string key = builder.Configuration["Management:PlatformSigningKey"] ?? throw new InvalidOperationException("Management key is required for organization API.");
            builder.Services.AddSingleton(new ManagementAssertion(key, "huzstudio-platform-management"));
        }
        return true;
    }
}
