using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Operator workspace tables: dual control, tickets, notifications, saved views, deployments, alert and dunning state.</summary>
internal static class AdminWorkspaceModel
{
    internal static void Configure(ModelBuilder builder)
    {
        builder.Entity<AdminApprovalRequest>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.Kind).HasMaxLength(32); entity.Property(row => row.TargetType).HasMaxLength(32);
            entity.Property(row => row.TargetId).HasMaxLength(128); entity.Property(row => row.Summary).HasMaxLength(300); entity.Property(row => row.Reason).HasMaxLength(500);
            entity.Property(row => row.RequestedBy).HasMaxLength(128); entity.Property(row => row.Status).HasMaxLength(16); entity.Property(row => row.DecidedBy).HasMaxLength(128);
            entity.Property(row => row.DecisionNote).HasMaxLength(500); entity.Property(row => row.ResultCode).HasMaxLength(32); entity.Property(row => row.Version).IsConcurrencyToken();
            entity.HasIndex(row => new { row.Status, row.RequestedAt }); entity.HasIndex(row => new { row.RequestedAt, row.Id });
            entity.HasIndex(row => new { row.Kind, row.TargetId }).IsUnique().HasFilter("\"Status\" = 'pending'");
        });
        builder.Entity<AdminTicket>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.Subject).HasMaxLength(200); entity.Property(row => row.Status).HasMaxLength(16);
            entity.Property(row => row.Priority).HasMaxLength(16); entity.Property(row => row.AssigneeId).HasMaxLength(128); entity.Property(row => row.TargetType).HasMaxLength(32);
            entity.Property(row => row.TargetId).HasMaxLength(128); entity.Property(row => row.CreatedBy).HasMaxLength(128); entity.Property(row => row.Version).IsConcurrencyToken();
            entity.HasIndex(row => new { row.UpdatedAt, row.Id }); entity.HasIndex(row => new { row.Status, row.DueAt }); entity.HasIndex(row => new { row.TargetType, row.TargetId });
            entity.HasIndex(row => row.AssigneeId);
        });
        builder.Entity<AdminTicketComment>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.AuthorId).HasMaxLength(128); entity.Property(row => row.Body).HasMaxLength(4000);
            entity.HasOne<AdminTicket>().WithMany().HasForeignKey(row => row.TicketId).OnDelete(DeleteBehavior.Cascade); entity.HasIndex(row => new { row.TicketId, row.CreatedAt });
        });
        builder.Entity<AdminNotification>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.Kind).HasMaxLength(32);
            entity.Property(row => row.Title).HasMaxLength(200); entity.Property(row => row.Link).HasMaxLength(200);
            entity.HasOne<AdminUser>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(row => new { row.UserId, row.CreatedAt }); entity.HasIndex(row => row.CreatedAt);
        });
        builder.Entity<AdminSavedView>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.Screen).HasMaxLength(32);
            entity.Property(row => row.Name).HasMaxLength(80); entity.Property(row => row.Query).HasMaxLength(2000);
            entity.HasOne<AdminUser>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Cascade); entity.HasIndex(row => new { row.UserId, row.Screen });
        });
        builder.Entity<AdminUserPreference>(entity =>
        {
            entity.HasKey(row => new { row.UserId, row.Key }); entity.Property(row => row.Key).HasMaxLength(64);
            entity.Property(row => row.Value).HasMaxLength(200); entity.HasOne<AdminUser>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<AdminSetting>(entity =>
        {
            entity.HasKey(row => row.Key); entity.Property(row => row.Key).HasMaxLength(64); entity.Property(row => row.Value).HasMaxLength(2000);
            entity.Property(row => row.UpdatedBy).HasMaxLength(128); entity.Property(row => row.Version).IsConcurrencyToken();
        });
        builder.Entity<AdminDeployment>(entity =>
        {
            entity.HasKey(row => row.Id); entity.Property(row => row.Service).HasMaxLength(64); entity.Property(row => row.Revision).HasMaxLength(64);
            entity.Property(row => row.Environment).HasMaxLength(32); entity.Property(row => row.Status).HasMaxLength(16); entity.Property(row => row.Actor).HasMaxLength(100);
            entity.Property(row => row.Detail).HasMaxLength(200); entity.HasIndex(row => new { row.StartedAt, row.Id }); entity.HasIndex(row => new { row.Service, row.StartedAt });
        });
        builder.Entity<AdminAlertState>(entity => { entity.HasKey(row => row.Key); entity.Property(row => row.Key).HasMaxLength(200); entity.Property(row => row.State).HasMaxLength(16); });
        builder.Entity<AdminDunningRecord>(entity => { entity.HasKey(row => row.OrganizationId); entity.HasIndex(row => row.LastSentAt); });
    }
}
