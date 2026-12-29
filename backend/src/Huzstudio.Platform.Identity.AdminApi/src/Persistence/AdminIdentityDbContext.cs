using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

public sealed class AdminIdentityDbContext(DbContextOptions<AdminIdentityDbContext> options) : IdentityDbContext<AdminUser>(options)
{
    public DbSet<AdminBootstrapState> Bootstrap => Set<AdminBootstrapState>();
    public DbSet<StudioMessage> StudioMessages => Set<StudioMessage>();
    public DbSet<SiteVisit> SiteVisits => Set<SiteVisit>();
    public DbSet<AdminSession> Sessions => Set<AdminSession>();
    public DbSet<AdminChallenge> Challenges => Set<AdminChallenge>();
    public DbSet<AdminOutboxMessage> Outbox => Set<AdminOutboxMessage>();
    public DbSet<AdminAuditEntry> Audit => Set<AdminAuditEntry>();
    public DbSet<AdminRoleDefinition> RoleDefinitions => Set<AdminRoleDefinition>();
    public DbSet<AdminApprovalRequest> Approvals => Set<AdminApprovalRequest>();
    public DbSet<AdminTicket> Tickets => Set<AdminTicket>();
    public DbSet<AdminTicketComment> TicketComments => Set<AdminTicketComment>();
    public DbSet<AdminNotification> Notifications => Set<AdminNotification>();
    public DbSet<AdminSavedView> SavedViews => Set<AdminSavedView>();
    public DbSet<AdminUserPreference> Preferences => Set<AdminUserPreference>();
    public DbSet<AdminSetting> Settings => Set<AdminSetting>();
    public DbSet<AdminDeployment> Deployments => Set<AdminDeployment>();
    public DbSet<AdminAlertState> AlertStates => Set<AdminAlertState>();
    public DbSet<AdminDunningRecord> DunningRecords => Set<AdminDunningRecord>();
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<StudioMessage>(entity =>
        {
            entity.Property(x => x.Email).HasMaxLength(254);
            entity.Property(x => x.Subject).HasMaxLength(2000);
            entity.Property(x => x.Body).HasMaxLength(1200);
            entity.HasIndex(x => x.CreatedAt);
        });
        builder.Entity<AdminUser>(entity =>
        {
            entity.HasIndex(user => user.NormalizedEmail).IsUnique(); entity.Property(user => user.FirstName).HasMaxLength(100);
            entity.Property(user => user.LastName).HasMaxLength(100); entity.HasIndex(user => new { user.CreatedAt, user.Id });
        });
        builder.Entity<AdminBootstrapState>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.Id).ValueGeneratedNever();
            entity.ToTable(table => table.HasCheckConstraint("CK_AdminBootstrap_Singleton", "\"Id\" = 1"));
            entity.HasOne<AdminUser>().WithMany().HasForeignKey(row => row.RootUserId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AdminSession>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.SecurityStamp).HasMaxLength(128);
            entity.HasOne<AdminUser>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(row => new { row.UserId, row.CreatedAt }); entity.HasIndex(row => row.ExpiresAt);
        });
        builder.Entity<AdminChallenge>(entity =>
        {
            entity.HasKey(row => new { row.UserId, row.Purpose }); entity.Property(row => row.Purpose).HasMaxLength(32); entity.Property(row => row.TokenHash).HasMaxLength(64);
            entity.HasOne<AdminUser>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Cascade); entity.HasIndex(row => row.ExpiresAt);
        });
        builder.Entity<AdminOutboxMessage>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.Purpose).HasMaxLength(32); entity.Property(row => row.TokenHash).HasMaxLength(64);
            entity.Property(row => row.ProtectedPayload).HasMaxLength(16384);
            entity.HasOne<AdminUser>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(row => new { row.CreatedAt, row.Id }).HasFilter("\"DeliveredAt\" IS NULL"); entity.HasIndex(row => row.ExpiresAt);
        });
        builder.Entity<AdminAuditEntry>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.ActorId).HasMaxLength(128); entity.Property(row => row.TargetId).HasMaxLength(128);
            entity.Property(row => row.TargetType).HasMaxLength(32); entity.Property(row => row.Event).HasMaxLength(64); entity.Property(row => row.Outcome).HasMaxLength(16);
            entity.HasIndex(row => new { row.OccurredAt, row.Id }); entity.HasIndex(row => new { row.ActorId, row.OccurredAt });
            entity.HasIndex(row => new { row.TargetType, row.TargetId, row.OccurredAt }); entity.HasIndex(row => new { row.Event, row.OccurredAt });
        });
        builder.Entity<AdminRoleDefinition>(entity =>
        {
            entity.HasKey(row => row.RoleId); entity.Property(row => row.Description).HasMaxLength(250);
            entity.HasOne<IdentityRole>().WithOne().HasForeignKey<AdminRoleDefinition>(row => row.RoleId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(row => new { row.CreatedAt, row.RoleId });
        });
        builder.Entity<SiteVisit>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.Site).HasMaxLength(16);
            entity.Property(row => row.CountryCode).HasMaxLength(2);
            entity.Property(row => row.IpAddress).HasMaxLength(45); entity.Property(row => row.Route).HasMaxLength(42);
            entity.Property(row => row.Browser).HasMaxLength(16); entity.Property(row => row.Device).HasMaxLength(16);
            entity.HasIndex(row => new { row.CreatedAt, row.Id });
            entity.HasIndex(row => new { row.Site, row.CreatedAt, row.Id });
            entity.HasIndex(row => new { row.IpAddress, row.CreatedAt, row.Id });
        });
        AdminWorkspaceModel.Configure(builder);
    }
}
