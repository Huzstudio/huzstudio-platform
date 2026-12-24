using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Huzstudio.Platform.Identity.PublicApi;

public sealed class PublicIdentityDesignFactory : IDesignTimeDbContextFactory<PublicIdentityDbContext>
{
    public PublicIdentityDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PublicIdentityDbContext>()
            .UseNpgsql("Host=localhost;Database=design_only").UseOpenIddict().Options;
        return new(options);
    }
}
