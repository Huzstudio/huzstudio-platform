using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Huzstudio.Platform.Identity.AdminApi;

public sealed class AdminIdentityDesignFactory : IDesignTimeDbContextFactory<AdminIdentityDbContext>
{
    public AdminIdentityDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AdminIdentityDbContext>()
            .UseNpgsql("Host=localhost;Database=design_only").UseOpenIddict().Options;
        return new(options);
    }
}
