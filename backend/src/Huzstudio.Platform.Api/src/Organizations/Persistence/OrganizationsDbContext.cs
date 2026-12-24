using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Api;

public sealed class OrganizationsDbContext(DbContextOptions<OrganizationsDbContext> options) : DbContext(options)
{
    public DbSet<LocationEntry> Locations => Set<LocationEntry>();
    public DbSet<LocationDataset> LocationDatasets => Set<LocationDataset>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<OrganizationMember> Members => Set<OrganizationMember>();
    public DbSet<PlatformProduct> Products => Set<PlatformProduct>();
    public DbSet<OrganizationProduct> Access => Set<OrganizationProduct>();
    public DbSet<OrganizationAudit> Audit => Set<OrganizationAudit>();
    public DbSet<DineOrganizationProvision> DineProvisions => Set<DineOrganizationProvision>();
    public DbSet<PlatformCommandReceipt> Receipts => Set<PlatformCommandReceipt>();
    public DbSet<PlatformAnnouncement> Announcements => Set<PlatformAnnouncement>();
    public DbSet<PlatformFeatureFlag> FeatureFlags => Set<PlatformFeatureFlag>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        LocationModel.Configure(model);
        model.Entity<DineOrganizationProvision>(entity =>
        {
            entity.HasKey(row => new { row.Subject, row.RequestId }); entity.Property(row => row.Subject).HasMaxLength(36); entity.Property(row => row.RequestHash).HasMaxLength(64);
            entity.HasOne<Organization>().WithMany().HasForeignKey(row => row.OrganizationId).OnDelete(DeleteBehavior.Cascade);
        });
        model.Entity<Organization>(entity => { entity.HasKey(row => row.Id); entity.Property(row => row.Name).HasMaxLength(200); entity.Property(row => row.Version).IsConcurrencyToken(); entity.HasIndex(row => new { row.CreatedAt, row.Id }); });
        model.Entity<OrganizationMember>(entity =>
        {
            entity.HasKey(row => new { row.OrganizationId, row.UserId }); entity.Property(row => row.UserId).HasMaxLength(36); entity.Property(row => row.Role).HasMaxLength(16);
            entity.HasOne<Organization>().WithMany().HasForeignKey(row => row.OrganizationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(row => row.UserId); entity.ToTable(table => table.HasCheckConstraint("CK_OrganizationMember_Role", "\"Role\" IN ('Owner', 'Administrator', 'Member')"));
        });
        model.Entity<PlatformProduct>(entity => { entity.HasKey(row => row.Id); entity.Property(row => row.Id).HasMaxLength(64); entity.Property(row => row.Name).HasMaxLength(100); entity.Property(row => row.Version).IsConcurrencyToken(); });
        model.Entity<OrganizationProduct>(entity =>
        {
            entity.HasKey(row => new { row.OrganizationId, row.ProductId }); entity.Property(row => row.ProductId).HasMaxLength(64);
            entity.HasOne<Organization>().WithMany().HasForeignKey(row => row.OrganizationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<PlatformProduct>().WithMany().HasForeignKey(row => row.ProductId).OnDelete(DeleteBehavior.Restrict); entity.HasIndex(row => row.ProductId);
        });
        model.Entity<OrganizationAudit>(entity => { entity.HasKey(row => row.Id); entity.Property(row => row.ActorId).HasMaxLength(36); entity.Property(row => row.Action).HasMaxLength(64); entity.Property(row => row.TargetId).HasMaxLength(64); entity.HasIndex(row => row.OccurredAt); });
        model.Entity<PlatformCommandReceipt>(entity => { entity.HasKey(row => row.Id); entity.Property(row => row.Id).HasMaxLength(64); entity.HasIndex(row => row.CreatedAt); });
        model.Entity<PlatformAnnouncement>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.Product).HasMaxLength(64); entity.Property(row => row.Severity).HasMaxLength(16); entity.Property(row => row.Message).HasMaxLength(500);
            entity.Property(row => row.CreatedBy).HasMaxLength(36); entity.Property(row => row.Version).IsConcurrencyToken(); entity.HasIndex(row => new { row.EndsAt, row.StartsAt });
        });
        model.Entity<PlatformFeatureFlag>(entity =>
        {
            entity.HasKey(row => row.Key); entity.Property(row => row.Key).HasMaxLength(64); entity.Property(row => row.Description).HasMaxLength(250);
            entity.Property(row => row.Products).HasMaxLength(2048); entity.Property(row => row.Organizations).HasMaxLength(8192); entity.Property(row => row.UpdatedBy).HasMaxLength(36);
            entity.Property(row => row.Version).IsConcurrencyToken();
        });
    }
}
