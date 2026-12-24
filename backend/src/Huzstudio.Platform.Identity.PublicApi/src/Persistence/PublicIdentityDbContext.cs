using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.PublicApi;

public sealed class PublicIdentityDbContext(DbContextOptions<PublicIdentityDbContext> options) : IdentityDbContext<PublicUser>(options)
{
    public DbSet<PublicUserManagementAudit> ManagementAudit => Set<PublicUserManagementAudit>();
    public DbSet<ManagementCommandReceipt> ManagementReceipts => Set<ManagementCommandReceipt>();
    public DbSet<MailMessage> MailMessages => Set<MailMessage>();
    public DbSet<MailTemplate> MailTemplates => Set<MailTemplate>();
    public DbSet<MailPreference> MailPreferences => Set<MailPreference>();
    public DbSet<ConfirmationOutbox> ConfirmationOutbox => Set<ConfirmationOutbox>();

    public DbSet<ProfilePhotoObject> PhotoObjects => Set<ProfilePhotoObject>();
    public DbSet<PublicProfile> Profiles => Set<PublicProfile>();
    public DbSet<PublicSession> Sessions => Set<PublicSession>();
    public DbSet<AccountChallenge> Challenges => Set<AccountChallenge>();
    public DbSet<IdentityAuditEvent> AuditEvents => Set<IdentityAuditEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<MailMessage>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.UserId).HasMaxLength(36);
            entity.Property(row => row.Recipient).HasMaxLength(254);
            entity.Property(row => row.Subject).HasMaxLength(200);
            entity.Property(row => row.Purpose).HasMaxLength(32);
            entity.Property(row => row.Category).HasMaxLength(16).HasDefaultValue("operational");
            entity.Property(row => row.Status).HasMaxLength(16);
            entity.Property(row => row.ProtectedBody).HasMaxLength(32768);
            entity.Property(row => row.ActorId).HasMaxLength(36);
            entity.Property(row => row.RequestHash).HasMaxLength(64);
            entity.Property(row => row.LastError).HasMaxLength(64);
            entity.Property(row => row.Version).IsConcurrencyToken();
            entity.HasIndex(row => new { row.CreatedAt, row.Id });
            entity.HasIndex(row => row.BatchId);
            entity.HasIndex(row => new { row.Status, row.NextAttemptAt });
        });
        builder.Entity<MailTemplate>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.Name).HasMaxLength(80); entity.Property(row => row.Subject).HasMaxLength(200);
            entity.Property(row => row.Body).HasMaxLength(8000); entity.Property(row => row.Category).HasMaxLength(16); entity.Property(row => row.UpdatedBy).HasMaxLength(36);
            entity.Property(row => row.Version).IsConcurrencyToken(); entity.HasIndex(row => row.Name).IsUnique();
        });
        builder.Entity<MailPreference>(entity =>
        {
            entity.HasKey(row => row.UserId); entity.Property(row => row.Source).HasMaxLength(16);
            entity.HasOne<PublicUser>().WithOne().HasForeignKey<MailPreference>(row => row.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(row => row.MarketingOptIn);
        });
        builder.Entity<PublicUserManagementAudit>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.ActorId).HasMaxLength(36); entity.Property(row => row.UserId).HasMaxLength(36);
            entity.Property(row => row.Action).HasMaxLength(64); entity.HasIndex(row => row.OccurredAt);
        });
        builder.Entity<ManagementCommandReceipt>(entity => { entity.HasKey(row => row.Id); entity.Property(row => row.Id).HasMaxLength(64); entity.HasIndex(row => row.CreatedAt); });
        builder.Entity<PublicUser>().HasIndex(user => user.DeletionScheduledAt);
        builder.Entity<PublicUser>().HasIndex(user => user.NormalizedEmail).IsUnique();
        builder.Entity<PublicUser>().HasIndex(user => user.NormalizedEmail, "IX_PublicUsers_NormalizedEmail_Prefix").HasOperators("varchar_pattern_ops");
        builder.Entity<PublicUser>().Property(user => user.ConfirmationTokenHash).HasMaxLength(64);
        builder.Entity<PublicProfile>(entity =>
        {
            entity.HasKey(row => row.UserId);
            entity.HasOne<PublicUser>().WithOne().HasForeignKey<PublicProfile>(row => row.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.Property(row => row.FirstName).HasMaxLength(100); entity.Property(row => row.LastName).HasMaxLength(100);
            entity.Property(row => row.CountryId); entity.Property(row => row.AdministrativeAreaId); entity.Property(row => row.AdministrativeDistrictId);
            entity.Property(row => row.LegacyCountryCode).HasColumnName("CountryCode").HasMaxLength(2);
            entity.Property(row => row.LegacyCity).HasColumnName("City").HasMaxLength(100);
            entity.Property(row => row.LegacyDistrict).HasColumnName("District").HasMaxLength(100);
            entity.Property(row => row.PhoneNumber).HasMaxLength(16);
            entity.Property(row => row.Version).IsConcurrencyToken();
            entity.Property(row => row.PhotoKey).HasMaxLength(200);
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_ProfileLocationIdsPositive", "(\"CountryId\" IS NULL OR \"CountryId\" > 0) AND (\"AdministrativeAreaId\" IS NULL OR \"AdministrativeAreaId\" > 0) AND (\"AdministrativeDistrictId\" IS NULL OR \"AdministrativeDistrictId\" > 0)");
                table.HasCheckConstraint("CK_ProfileLocationHierarchy", "(\"AdministrativeAreaId\" IS NULL OR \"CountryId\" IS NOT NULL) AND (\"AdministrativeDistrictId\" IS NULL OR (\"CountryId\" IS NOT NULL AND \"AdministrativeAreaId\" IS NOT NULL))");
            });
        });
        builder.Entity<ProfilePhotoObject>(entity =>
        {
            entity.HasKey(row => row.Key); entity.Property(row => row.Key).HasMaxLength(200);
            entity.HasIndex(row => new { row.PendingDelete, row.CreatedAt });
        });
        builder.Entity<PublicSession>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.SecurityStamp).HasMaxLength(128);
            entity.HasOne<PublicUser>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(row => new { row.UserId, row.CreatedAt }); entity.HasIndex(row => row.ExpiresAt);
        });
        builder.Entity<AccountChallenge>(entity =>
        {
            entity.HasKey(row => new { row.UserId, row.Purpose }); entity.Property(row => row.Purpose).HasMaxLength(32);
            entity.Property(row => row.TokenHash).HasMaxLength(64); entity.Property(row => row.Destination).HasMaxLength(254);
            entity.HasOne<PublicUser>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(row => row.ExpiresAt);
        });
        builder.Entity<IdentityAuditEvent>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.UserId).HasMaxLength(128); entity.Property(row => row.Event).HasMaxLength(64);
            entity.HasIndex(row => row.OccurredAt); entity.HasIndex(row => new { row.UserId, row.OccurredAt });
        });
        builder.Entity<ConfirmationOutbox>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Purpose).HasMaxLength(32).HasDefaultValue("confirmation");
            entity.Property(row => row.TokenHash).HasMaxLength(64);
            entity.Property(row => row.ProtectedPayload).HasMaxLength(16384);
            entity.HasOne<PublicUser>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(row => new { row.CreatedAt, row.Id }).HasFilter("\"DeliveredAt\" IS NULL");
            entity.HasIndex(row => row.ExpiresAt);
        });
    }
}
