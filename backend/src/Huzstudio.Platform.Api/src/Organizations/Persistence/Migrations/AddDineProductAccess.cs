using System;
using Huzstudio.Platform.Api;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Huzstudio.Platform.Api.Organizations.Persistence.Migrations;

[DbContext(typeof(OrganizationsDbContext))]
[Migration("20261024172145_AddDineProductAccess")]
public sealed class AddDineProductAccess : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
                INSERT INTO "Products" ("Id", "Name", "Disabled", "Version")
                VALUES ('dine', 'Dine', false, '31000000-0000-0000-0000-000000000001')
                ON CONFLICT ("Id") DO NOTHING;
                """);
        migrationBuilder.CreateTable(
            name: "DineProvisions",
            columns: table => new
            {
                Subject = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DineProvisions", x => new { x.Subject, x.RequestId });
                table.ForeignKey(
                    name: "FK_DineProvisions_Organizations_OrganizationId",
                    column: x => x.OrganizationId,
                    principalTable: "Organizations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_DineProvisions_OrganizationId",
            table: "DineProvisions",
            column: "OrganizationId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "DineProvisions");
    }
    /// <inheritdoc />
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
#pragma warning disable 612, 618
        modelBuilder
            .HasAnnotation("ProductVersion", "10.0.13")
            .HasAnnotation("Relational:MaxIdentifierLength", 63);

        NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

        modelBuilder.Entity("Huzstudio.Platform.Api.DineOrganizationProvision", b =>
            {
                b.Property<string>("Subject")
                    .HasMaxLength(36)
                    .HasColumnType("character varying(36)");

                b.Property<Guid>("RequestId")
                    .HasColumnType("uuid");

                b.Property<DateTimeOffset>("CreatedAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<Guid>("OrganizationId")
                    .HasColumnType("uuid");

                b.Property<string>("RequestHash")
                    .IsRequired()
                    .HasMaxLength(64)
                    .HasColumnType("character varying(64)");

                b.HasKey("Subject", "RequestId");

                b.HasIndex("OrganizationId");

                b.ToTable("DineProvisions");
            });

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

        modelBuilder.Entity("Huzstudio.Platform.Api.DineOrganizationProvision", b =>
            {
                b.HasOne("Huzstudio.Platform.Api.Organization", null)
                    .WithMany()
                    .HasForeignKey("OrganizationId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();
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
