using Huzstudio.Platform.Api;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using System;

#nullable disable

namespace Huzstudio.Platform.Api.Locations.Persistence.Migrations;

[DbContext(typeof(OrganizationsDbContext))]
[Migration("20261024095435_AddGlobalLocations")]
public sealed class AddGlobalLocations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "LocationDatasets",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                ImportedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Manifest = table.Column<string>(type: "text", nullable: false),
                Count = table.Column<long>(type: "bigint", nullable: false),
                SnapshotId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LocationDatasets", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Locations",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                AsciiName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                SearchName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                CountryCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                ContinentCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                Level = table.Column<int>(type: "integer", nullable: false),
                ParentId = table.Column<long>(type: "bigint", nullable: true),
                Ancestors = table.Column<long[]>(type: "bigint[]", nullable: false),
                Latitude = table.Column<double>(type: "double precision", nullable: true),
                Longitude = table.Column<double>(type: "double precision", nullable: true),
                SourceModified = table.Column<DateOnly>(type: "date", nullable: true),
                ParentIncomplete = table.Column<bool>(type: "boolean", nullable: false),
                Disabled = table.Column<bool>(type: "boolean", nullable: false),
                SourcePresent = table.Column<bool>(type: "boolean", nullable: false),
                SnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                Version = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Locations", x => x.Id);
                table.CheckConstraint("CK_LocationKind", "\"Kind\" IN ('country','administrative','locality')");
                table.CheckConstraint("CK_LocationLevel", "\"Level\" BETWEEN 0 AND 5");
            });

        migrationBuilder.CreateIndex(
            name: "IX_Locations_CountryCode_Kind_Id",
            table: "Locations",
            columns: new[] { "CountryCode", "Kind", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_Locations_Kind_Id",
            table: "Locations",
            columns: new[] { "Kind", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_Locations_ParentId_Id",
            table: "Locations",
            columns: new[] { "ParentId", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_Locations_SearchName",
            table: "Locations",
            column: "SearchName")
            .Annotation("Npgsql:IndexOperators", new[] { "varchar_pattern_ops" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "LocationDatasets");

        migrationBuilder.DropTable(
            name: "Locations");
    }

    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
#pragma warning disable 612, 618
        modelBuilder
            .HasAnnotation("ProductVersion", "10.0.13")
            .HasAnnotation("Relational:MaxIdentifierLength", 63);

        NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

        modelBuilder.Entity("Huzstudio.Platform.Api.LocationDataset", b =>
            {
                b.Property<int>("Id")
                    .HasColumnType("integer");

                b.Property<long>("Count")
                    .HasColumnType("bigint");

                b.Property<DateTimeOffset>("ImportedAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<string>("Manifest")
                    .IsRequired()
                    .HasColumnType("text");

                b.Property<string>("Sha256")
                    .IsRequired()
                    .HasMaxLength(64)
                    .HasColumnType("character varying(64)");

                b.Property<Guid>("SnapshotId")
                    .HasColumnType("uuid");

                b.HasKey("Id");

                b.ToTable("LocationDatasets", (string)null);
            });

        modelBuilder.Entity("Huzstudio.Platform.Api.LocationEntry", b =>
            {
                b.Property<long>("Id")
                    .HasColumnType("bigint");

                b.PrimitiveCollection<long[]>("Ancestors")
                    .IsRequired()
                    .HasColumnType("bigint[]");

                b.Property<string>("AsciiName")
                    .IsRequired()
                    .HasMaxLength(200)
                    .HasColumnType("character varying(200)");

                b.Property<string>("ContinentCode")
                    .IsRequired()
                    .HasMaxLength(2)
                    .HasColumnType("character varying(2)");

                b.Property<string>("CountryCode")
                    .IsRequired()
                    .HasMaxLength(2)
                    .HasColumnType("character varying(2)");

                b.Property<bool>("Disabled")
                    .HasColumnType("boolean");

                b.Property<string>("Kind")
                    .IsRequired()
                    .HasMaxLength(16)
                    .HasColumnType("character varying(16)");

                b.Property<double?>("Latitude")
                    .HasColumnType("double precision");

                b.Property<int>("Level")
                    .HasColumnType("integer");

                b.Property<double?>("Longitude")
                    .HasColumnType("double precision");

                b.Property<string>("Name")
                    .IsRequired()
                    .HasMaxLength(200)
                    .HasColumnType("character varying(200)");

                b.Property<long?>("ParentId")
                    .HasColumnType("bigint");

                b.Property<bool>("ParentIncomplete")
                    .HasColumnType("boolean");

                b.Property<string>("SearchName")
                    .IsRequired()
                    .HasMaxLength(200)
                    .HasColumnType("character varying(200)");

                b.Property<Guid>("SnapshotId")
                    .HasColumnType("uuid");

                b.Property<DateOnly?>("SourceModified")
                    .HasColumnType("date");

                b.Property<bool>("SourcePresent")
                    .HasColumnType("boolean");

                b.Property<Guid>("Version")
                    .IsConcurrencyToken()
                    .HasColumnType("uuid");

                b.HasKey("Id");

                b.HasIndex("SearchName");

                NpgsqlIndexBuilderExtensions.HasOperators(b.HasIndex("SearchName"), new[] { "varchar_pattern_ops" });

                b.HasIndex("Kind", "Id");

                b.HasIndex("ParentId", "Id");

                b.HasIndex("CountryCode", "Kind", "Id");

                b.ToTable("Locations", null, t =>
                    {
                        t.HasCheckConstraint("CK_LocationKind", "\"Kind\" IN ('country','administrative','locality')");

                        t.HasCheckConstraint("CK_LocationLevel", "\"Level\" BETWEEN 0 AND 5");
                    });
            });

        modelBuilder.Entity("Huzstudio.Platform.Api.Organization", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("uuid");

                b.Property<DateTimeOffset>("CreatedAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<bool>("Disabled")
                    .HasColumnType("boolean");

                b.Property<string>("Name")
                    .IsRequired()
                    .HasMaxLength(200)
                    .HasColumnType("character varying(200)");

                b.Property<Guid>("Version")
                    .IsConcurrencyToken()
                    .HasColumnType("uuid");

                b.HasKey("Id");

                b.HasIndex("CreatedAt", "Id");

                b.ToTable("Organizations");
            });

        modelBuilder.Entity("Huzstudio.Platform.Api.OrganizationAudit", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("uuid");

                b.Property<string>("Action")
                    .IsRequired()
                    .HasMaxLength(64)
                    .HasColumnType("character varying(64)");

                b.Property<string>("ActorId")
                    .IsRequired()
                    .HasMaxLength(36)
                    .HasColumnType("character varying(36)");

                b.Property<DateTimeOffset>("OccurredAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<string>("TargetId")
                    .IsRequired()
                    .HasMaxLength(64)
                    .HasColumnType("character varying(64)");

                b.HasKey("Id");

                b.HasIndex("OccurredAt");

                b.ToTable("Audit");
            });

        modelBuilder.Entity("Huzstudio.Platform.Api.OrganizationMember", b =>
            {
                b.Property<Guid>("OrganizationId")
                    .HasColumnType("uuid");

                b.Property<string>("UserId")
                    .HasMaxLength(36)
                    .HasColumnType("character varying(36)");

                b.Property<string>("Role")
                    .IsRequired()
                    .HasMaxLength(16)
                    .HasColumnType("character varying(16)");

                b.HasKey("OrganizationId", "UserId");

                b.HasIndex("UserId");

                b.ToTable("Members", t =>
                    {
                        t.HasCheckConstraint("CK_OrganizationMember_Role", "\"Role\" IN ('Owner', 'Administrator', 'Member')");
                    });
            });

        modelBuilder.Entity("Huzstudio.Platform.Api.OrganizationProduct", b =>
            {
                b.Property<Guid>("OrganizationId")
                    .HasColumnType("uuid");

                b.Property<string>("ProductId")
                    .HasMaxLength(64)
                    .HasColumnType("character varying(64)");

                b.HasKey("OrganizationId", "ProductId");

                b.HasIndex("ProductId");

                b.ToTable("Access");
            });

        modelBuilder.Entity("Huzstudio.Platform.Api.PlatformCommandReceipt", b =>
            {
                b.Property<string>("Id")
                    .HasMaxLength(64)
                    .HasColumnType("character varying(64)");

                b.Property<DateTimeOffset>("CreatedAt")
                    .HasColumnType("timestamp with time zone");

                b.HasKey("Id");

                b.HasIndex("CreatedAt");

                b.ToTable("Receipts");
            });

        modelBuilder.Entity("Huzstudio.Platform.Api.PlatformProduct", b =>
            {
                b.Property<string>("Id")
                    .HasMaxLength(64)
                    .HasColumnType("character varying(64)");

                b.Property<bool>("Disabled")
                    .HasColumnType("boolean");

                b.Property<string>("Name")
                    .IsRequired()
                    .HasMaxLength(100)
                    .HasColumnType("character varying(100)");

                b.Property<Guid>("Version")
                    .IsConcurrencyToken()
                    .HasColumnType("uuid");

                b.HasKey("Id");

                b.ToTable("Products");
            });

        modelBuilder.Entity("Huzstudio.Platform.Api.OrganizationMember", b =>
            {
                b.HasOne("Huzstudio.Platform.Api.Organization", null)
                    .WithMany()
                    .HasForeignKey("OrganizationId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();
            });

        modelBuilder.Entity("Huzstudio.Platform.Api.OrganizationProduct", b =>
            {
                b.HasOne("Huzstudio.Platform.Api.Organization", null)
                    .WithMany()
                    .HasForeignKey("OrganizationId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();

                b.HasOne("Huzstudio.Platform.Api.PlatformProduct", null)
                    .WithMany()
                    .HasForeignKey("ProductId")
                    .OnDelete(DeleteBehavior.Restrict)
                    .IsRequired();
            });
#pragma warning restore 612, 618
    }
}
