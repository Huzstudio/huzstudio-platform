using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Api;

internal static class LocationModel
{
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<LocationEntry>(entity =>
        {
            entity.ToTable("Locations"); entity.HasKey(row => row.Id); entity.Property(row => row.Id).ValueGeneratedNever();
            entity.Property(row => row.Name).HasMaxLength(200); entity.Property(row => row.AsciiName).HasMaxLength(200);
            entity.Property(row => row.SearchName).HasMaxLength(200); entity.Property(row => row.CountryCode).HasMaxLength(2);
            entity.Property(row => row.ContinentCode).HasMaxLength(2); entity.Property(row => row.Kind).HasMaxLength(16);
            entity.Property(row => row.Version).IsConcurrencyToken();
            entity.HasIndex(row => new { row.ParentId, row.Id }); entity.HasIndex(row => new { row.CountryCode, row.Kind, row.Id });
            entity.HasIndex(row => new { row.Kind, row.Id });
            entity.HasIndex(row => row.SearchName).HasOperators("varchar_pattern_ops");
            entity.ToTable(table => { table.HasCheckConstraint("CK_LocationKind", "\"Kind\" IN ('country','administrative','locality')"); table.HasCheckConstraint("CK_LocationLevel", "\"Level\" BETWEEN 0 AND 5"); });
        });
        model.Entity<LocationDataset>(entity => { entity.ToTable("LocationDatasets"); entity.HasKey(row => row.Id); entity.Property(row => row.Id).ValueGeneratedNever(); entity.Property(row => row.Sha256).HasMaxLength(64); });
    }
}
