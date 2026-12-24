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
[Migration("20261023202304_InitialOrganizations")]
public sealed class InitialOrganizations : Migration
{

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Audit",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ActorId = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                Action = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                TargetId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Audit", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Organizations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Disabled = table.Column<bool>(type: "boolean", nullable: false),
                Version = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Organizations", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Products",
            columns: table => new
            {
                Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Disabled = table.Column<bool>(type: "boolean", nullable: false),
                Version = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Products", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Receipts",
            columns: table => new
            {
                Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Receipts", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Members",
            columns: table => new
            {
                OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                Role = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Members", x => new { x.OrganizationId, x.UserId });
                table.CheckConstraint("CK_OrganizationMember_Role", "\"Role\" IN ('Owner', 'Administrator', 'Member')");
                table.ForeignKey(
                    name: "FK_Members_Organizations_OrganizationId",
                    column: x => x.OrganizationId,
                    principalTable: "Organizations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Access",
            columns: table => new
            {
                OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                ProductId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Access", x => new { x.OrganizationId, x.ProductId });
                table.ForeignKey(
                    name: "FK_Access_Organizations_OrganizationId",
                    column: x => x.OrganizationId,
                    principalTable: "Organizations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Access_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Access_ProductId",
            table: "Access",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_Audit_OccurredAt",
            table: "Audit",
            column: "OccurredAt");

        migrationBuilder.CreateIndex(
            name: "IX_Members_UserId",
            table: "Members",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Organizations_CreatedAt_Id",
            table: "Organizations",
            columns: new[] { "CreatedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_Receipts_CreatedAt",
            table: "Receipts",
            column: "CreatedAt");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Access");

        migrationBuilder.DropTable(
            name: "Audit");

        migrationBuilder.DropTable(
            name: "Members");

        migrationBuilder.DropTable(
            name: "Receipts");

        migrationBuilder.DropTable(
            name: "Products");

        migrationBuilder.DropTable(
            name: "Organizations");
    }
    /// <inheritdoc />
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
#pragma warning disable 612, 618
        modelBuilder
            .HasAnnotation("ProductVersion", "10.0.13")
            .HasAnnotation("Relational:MaxIdentifierLength", 63);

        NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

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
