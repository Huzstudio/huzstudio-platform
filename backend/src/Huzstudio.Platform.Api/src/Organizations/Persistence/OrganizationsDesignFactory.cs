using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Huzstudio.Platform.Api;

public sealed class OrganizationsDesignFactory : IDesignTimeDbContextFactory<OrganizationsDbContext>
{
    public OrganizationsDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<OrganizationsDbContext>().UseNpgsql("Host=localhost;Database=design_only;Username=design_only;Password=unused").Options);
}
