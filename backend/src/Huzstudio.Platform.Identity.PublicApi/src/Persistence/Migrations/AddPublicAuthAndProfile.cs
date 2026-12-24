using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using System;

#nullable disable

namespace Huzstudio.Platform.Identity.PublicApi.Persistence.Migrations;

[DbContext(typeof(PublicIdentityDbContext))]
[Migration("20261023183047_AddPublicAuthAndProfile")]
public class AddPublicAuthAndProfile : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Purpose",
            table: "ConfirmationOutbox",
            type: "character varying(32)",
            maxLength: 32,
            nullable: false,
            defaultValue: "confirmation");

        migrationBuilder.AddColumn<bool>(
            name: "Disabled",
            table: "AspNetUsers",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "AuditEvents",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                Event = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditEvents", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Challenges",
            columns: table => new
            {
                UserId = table.Column<string>(type: "text", nullable: false),
                Purpose = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Destination = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Challenges", x => new { x.UserId, x.Purpose });
                table.ForeignKey(
                    name: "FK_Challenges_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PhotoObjects",
            columns: table => new
            {
                Key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                PendingDelete = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PhotoObjects", x => x.Key);
            });

        migrationBuilder.CreateTable(
            name: "Profiles",
            columns: table => new
            {
                UserId = table.Column<string>(type: "text", nullable: false),
                FirstName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                LastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                BirthDate = table.Column<DateOnly>(type: "date", nullable: true),
                CountryCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                District = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                PhoneNumber = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                PhotoKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Version = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Profiles", x => x.UserId);
                table.ForeignKey(
                    name: "FK_Profiles_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Sessions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<string>(type: "text", nullable: false),
                SecurityStamp = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Sessions", x => x.Id);
                table.ForeignKey(
                    name: "FK_Sessions_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuditEvents_OccurredAt",
            table: "AuditEvents",
            column: "OccurredAt");

        migrationBuilder.CreateIndex(
            name: "IX_AuditEvents_UserId_OccurredAt",
            table: "AuditEvents",
            columns: new[] { "UserId", "OccurredAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Challenges_ExpiresAt",
            table: "Challenges",
            column: "ExpiresAt");

        migrationBuilder.CreateIndex(
            name: "IX_PhotoObjects_PendingDelete_CreatedAt",
            table: "PhotoObjects",
            columns: new[] { "PendingDelete", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Sessions_ExpiresAt",
            table: "Sessions",
            column: "ExpiresAt");

        migrationBuilder.CreateIndex(
            name: "IX_Sessions_UserId_CreatedAt",
            table: "Sessions",
            columns: new[] { "UserId", "CreatedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AuditEvents");

        migrationBuilder.DropTable(
            name: "Challenges");

        migrationBuilder.DropTable(
            name: "PhotoObjects");

        migrationBuilder.DropTable(
            name: "Profiles");

        migrationBuilder.DropTable(
            name: "Sessions");

        migrationBuilder.DropColumn(
            name: "Purpose",
            table: "ConfirmationOutbox");

        migrationBuilder.DropColumn(
            name: "Disabled",
            table: "AspNetUsers");
    }
    /// <inheritdoc />
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
#pragma warning disable 612, 618
        modelBuilder
            .HasAnnotation("ProductVersion", "10.0.13")
            .HasAnnotation("Relational:MaxIdentifierLength", 63);

        NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

        modelBuilder.Entity("Huzstudio.Platform.Identity.PublicApi.AccountChallenge", b =>
            {
                b.Property<string>("UserId")
                    .HasColumnType("text");

                b.Property<string>("Purpose")
                    .ValueGeneratedOnAdd()
                    .HasMaxLength(32)
                    .HasColumnType("character varying(32)")
                    .HasDefaultValue("confirmation");

                b.Property<DateTimeOffset>("CreatedAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<string>("Destination")
                    .HasMaxLength(254)
                    .HasColumnType("character varying(254)");

                b.Property<DateTimeOffset>("ExpiresAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<string>("TokenHash")
                    .IsRequired()
                    .HasMaxLength(64)
                    .HasColumnType("character varying(64)");

                b.HasKey("UserId", "Purpose");

                b.HasIndex("ExpiresAt");

                b.ToTable("Challenges");
            });

        modelBuilder.Entity("Huzstudio.Platform.Identity.PublicApi.ConfirmationOutbox", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("uuid");

                b.Property<DateTimeOffset>("CreatedAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<DateTimeOffset?>("DeliveredAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<DateTimeOffset>("ExpiresAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<string>("ProtectedPayload")
                    .IsRequired()
                    .HasMaxLength(16384)
                    .HasColumnType("character varying(16384)");

                b.Property<string>("Purpose")
                    .IsRequired()
                    .ValueGeneratedOnAdd()
                    .HasMaxLength(32)
                    .HasColumnType("character varying(32)")
                    .HasDefaultValue("confirmation");

                b.Property<string>("TokenHash")
                    .IsRequired()
                    .HasMaxLength(64)
                    .HasColumnType("character varying(64)");

                b.Property<string>("UserId")
                    .IsRequired()
                    .HasColumnType("text");

                b.HasKey("Id");

                b.HasIndex("ExpiresAt");

                b.HasIndex("UserId");

                b.HasIndex("CreatedAt", "Id")
                    .HasFilter("\"DeliveredAt\" IS NULL");

                b.ToTable("ConfirmationOutbox");
            });

        modelBuilder.Entity("Huzstudio.Platform.Identity.PublicApi.IdentityAuditEvent", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("uuid");

                b.Property<string>("Event")
                    .IsRequired()
                    .HasMaxLength(64)
                    .HasColumnType("character varying(64)");

                b.Property<DateTimeOffset>("OccurredAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<string>("UserId")
                    .IsRequired()
                    .HasMaxLength(128)
                    .HasColumnType("character varying(128)");

                b.HasKey("Id");

                b.HasIndex("OccurredAt");

                b.HasIndex("UserId", "OccurredAt");

                b.ToTable("AuditEvents");
            });

        modelBuilder.Entity("Huzstudio.Platform.Identity.PublicApi.ProfilePhotoObject", b =>
            {
                b.Property<string>("Key")
                    .HasMaxLength(200)
                    .HasColumnType("character varying(200)");

                b.Property<DateTimeOffset>("CreatedAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<bool>("PendingDelete")
                    .HasColumnType("boolean");

                b.HasKey("Key");

                b.HasIndex("PendingDelete", "CreatedAt");

                b.ToTable("PhotoObjects");
            });

        modelBuilder.Entity("Huzstudio.Platform.Identity.PublicApi.PublicProfile", b =>
            {
                b.Property<string>("UserId")
                    .HasColumnType("text");

                b.Property<DateOnly?>("BirthDate")
                    .HasColumnType("date");

                b.Property<string>("City")
                    .HasMaxLength(100)
                    .HasColumnType("character varying(100)");

                b.Property<string>("CountryCode")
                    .HasMaxLength(2)
                    .HasColumnType("character varying(2)");

                b.Property<string>("District")
                    .HasMaxLength(100)
                    .HasColumnType("character varying(100)");

                b.Property<string>("FirstName")
                    .IsRequired()
                    .HasMaxLength(100)
                    .HasColumnType("character varying(100)");

                b.Property<string>("LastName")
                    .IsRequired()
                    .HasMaxLength(100)
                    .HasColumnType("character varying(100)");

                b.Property<string>("PhoneNumber")
                    .HasMaxLength(16)
                    .HasColumnType("character varying(16)");

                b.Property<string>("PhotoKey")
                    .HasMaxLength(200)
                    .HasColumnType("character varying(200)");

                b.Property<Guid>("Version")
                    .IsConcurrencyToken()
                    .HasColumnType("uuid");

                b.HasKey("UserId");

                b.ToTable("Profiles");
            });

        modelBuilder.Entity("Huzstudio.Platform.Identity.PublicApi.PublicSession", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("uuid");

                b.Property<DateTimeOffset>("CreatedAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<DateTimeOffset>("ExpiresAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<DateTimeOffset?>("RevokedAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<string>("SecurityStamp")
                    .IsRequired()
                    .HasMaxLength(128)
                    .HasColumnType("character varying(128)");

                b.Property<string>("UserId")
                    .IsRequired()
                    .HasColumnType("text");

                b.HasKey("Id");

                b.HasIndex("ExpiresAt");

                b.HasIndex("UserId", "CreatedAt");

                b.ToTable("Sessions");
            });

        modelBuilder.Entity("Huzstudio.Platform.Identity.PublicApi.PublicUser", b =>
            {
                b.Property<string>("Id")
                    .HasColumnType("text");

                b.Property<int>("AccessFailedCount")
                    .HasColumnType("integer");

                b.Property<string>("ConcurrencyStamp")
                    .IsConcurrencyToken()
                    .HasColumnType("text");

                b.Property<DateTimeOffset?>("ConfirmationExpiresAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<DateTimeOffset?>("ConfirmationLastSentAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<string>("ConfirmationTokenHash")
                    .HasMaxLength(64)
                    .HasColumnType("character varying(64)");

                b.Property<bool>("Disabled")
                    .HasColumnType("boolean");

                b.Property<string>("Email")
                    .HasMaxLength(256)
                    .HasColumnType("character varying(256)");

                b.Property<bool>("EmailConfirmed")
                    .HasColumnType("boolean");

                b.Property<bool>("LockoutEnabled")
                    .HasColumnType("boolean");

                b.Property<DateTimeOffset?>("LockoutEnd")
                    .HasColumnType("timestamp with time zone");

                b.Property<string>("NormalizedEmail")
                    .HasMaxLength(256)
                    .HasColumnType("character varying(256)");

                b.Property<string>("NormalizedUserName")
                    .HasMaxLength(256)
                    .HasColumnType("character varying(256)");

                b.Property<string>("PasswordHash")
                    .HasColumnType("text");

                b.Property<string>("PhoneNumber")
                    .HasColumnType("text");

                b.Property<bool>("PhoneNumberConfirmed")
                    .HasColumnType("boolean");

                b.Property<string>("SecurityStamp")
                    .HasColumnType("text");

                b.Property<bool>("TwoFactorEnabled")
                    .HasColumnType("boolean");

                b.Property<string>("UserName")
                    .HasMaxLength(256)
                    .HasColumnType("character varying(256)");

                b.HasKey("Id");

                b.HasIndex("NormalizedEmail")
                    .IsUnique()
                    .HasDatabaseName("EmailIndex");

                b.HasIndex("NormalizedUserName")
                    .IsUnique()
                    .HasDatabaseName("UserNameIndex");

                b.ToTable("AspNetUsers", (string)null);
            });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRole", b =>
            {
                b.Property<string>("Id")
                    .HasColumnType("text");

                b.Property<string>("ConcurrencyStamp")
                    .IsConcurrencyToken()
                    .HasColumnType("text");

                b.Property<string>("Name")
                    .HasMaxLength(256)
                    .HasColumnType("character varying(256)");

                b.Property<string>("NormalizedName")
                    .HasMaxLength(256)
                    .HasColumnType("character varying(256)");

                b.HasKey("Id");

                b.HasIndex("NormalizedName")
                    .IsUnique()
                    .HasDatabaseName("RoleNameIndex");

                b.ToTable("AspNetRoles", (string)null);
            });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRoleClaim<string>", b =>
            {
                b.Property<int>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("integer");

                NpgsqlPropertyBuilderExtensions.UseIdentityByDefaultColumn(b.Property<int>("Id"));

                b.Property<string>("ClaimType")
                    .HasColumnType("text");

                b.Property<string>("ClaimValue")
                    .HasColumnType("text");

                b.Property<string>("RoleId")
                    .IsRequired()
                    .HasColumnType("text");

                b.HasKey("Id");

                b.HasIndex("RoleId");

                b.ToTable("AspNetRoleClaims", (string)null);
            });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserClaim<string>", b =>
            {
                b.Property<int>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("integer");

                NpgsqlPropertyBuilderExtensions.UseIdentityByDefaultColumn(b.Property<int>("Id"));

                b.Property<string>("ClaimType")
                    .HasColumnType("text");

                b.Property<string>("ClaimValue")
                    .HasColumnType("text");

                b.Property<string>("UserId")
                    .IsRequired()
                    .HasColumnType("text");

                b.HasKey("Id");

                b.HasIndex("UserId");

                b.ToTable("AspNetUserClaims", (string)null);
            });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserLogin<string>", b =>
            {
                b.Property<string>("LoginProvider")
                    .HasColumnType("text");

                b.Property<string>("ProviderKey")
                    .HasColumnType("text");

                b.Property<string>("ProviderDisplayName")
                    .HasColumnType("text");

                b.Property<string>("UserId")
                    .IsRequired()
                    .HasColumnType("text");

                b.HasKey("LoginProvider", "ProviderKey");

                b.HasIndex("UserId");

                b.ToTable("AspNetUserLogins", (string)null);
            });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserRole<string>", b =>
            {
                b.Property<string>("UserId")
                    .HasColumnType("text");

                b.Property<string>("RoleId")
                    .HasColumnType("text");

                b.HasKey("UserId", "RoleId");

                b.HasIndex("RoleId");

                b.ToTable("AspNetUserRoles", (string)null);
            });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserToken<string>", b =>
            {
                b.Property<string>("UserId")
                    .HasColumnType("text");

                b.Property<string>("LoginProvider")
                    .HasColumnType("text");

                b.Property<string>("Name")
                    .HasColumnType("text");

                b.Property<string>("Value")
                    .HasColumnType("text");

                b.HasKey("UserId", "LoginProvider", "Name");

                b.ToTable("AspNetUserTokens", (string)null);
            });

        modelBuilder.Entity("OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreApplication", b =>
            {
                b.Property<string>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("text");

                b.Property<string>("ApplicationType")
                    .HasMaxLength(50)
                    .HasColumnType("character varying(50)");

                b.Property<string>("ClientId")
                    .HasMaxLength(100)
                    .HasColumnType("character varying(100)");

                b.Property<string>("ClientSecret")
                    .HasColumnType("text");

                b.Property<string>("ClientType")
                    .HasMaxLength(50)
                    .HasColumnType("character varying(50)");

                b.Property<string>("ConcurrencyToken")
                    .IsConcurrencyToken()
                    .HasMaxLength(50)
                    .HasColumnType("character varying(50)");

                b.Property<string>("ConsentType")
                    .HasMaxLength(50)
                    .HasColumnType("character varying(50)");

                b.Property<string>("DisplayName")
                    .HasColumnType("text");

                b.Property<string>("DisplayNames")
                    .HasColumnType("text");

                b.Property<string>("JsonWebKeySet")
                    .HasColumnType("text");

                b.Property<string>("Permissions")
                    .HasColumnType("text");

                b.Property<string>("PostLogoutRedirectUris")
                    .HasColumnType("text");

                b.Property<string>("Properties")
                    .HasColumnType("text");

                b.Property<string>("RedirectUris")
                    .HasColumnType("text");

                b.Property<string>("Requirements")
                    .HasColumnType("text");

                b.Property<string>("Settings")
                    .HasColumnType("text");

                b.HasKey("Id");

                b.HasIndex("ClientId")
                    .IsUnique();

                b.ToTable("OpenIddictApplications", (string)null);
            });

        modelBuilder.Entity("OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreAuthorization", b =>
            {
                b.Property<string>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("text");

                b.Property<string>("ApplicationId")
                    .HasColumnType("text");

                b.Property<string>("ConcurrencyToken")
                    .IsConcurrencyToken()
                    .HasMaxLength(50)
                    .HasColumnType("character varying(50)");

                b.Property<DateTime?>("CreationDate")
                    .HasColumnType("timestamp with time zone");

                b.Property<string>("Properties")
                    .HasColumnType("text");

                b.Property<string>("Scopes")
                    .HasColumnType("text");

                b.Property<string>("Status")
                    .HasMaxLength(50)
                    .HasColumnType("character varying(50)");

                b.Property<string>("Subject")
                    .HasMaxLength(400)
                    .HasColumnType("character varying(400)");

                b.Property<string>("Type")
                    .HasMaxLength(50)
                    .HasColumnType("character varying(50)");

                b.HasKey("Id");

                b.HasIndex("ApplicationId", "Status", "Subject", "Type");

                b.ToTable("OpenIddictAuthorizations", (string)null);
            });

        modelBuilder.Entity("OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreScope", b =>
            {
                b.Property<string>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("text");

                b.Property<string>("ConcurrencyToken")
                    .IsConcurrencyToken()
                    .HasMaxLength(50)
                    .HasColumnType("character varying(50)");

                b.Property<string>("Description")
                    .HasColumnType("text");

                b.Property<string>("Descriptions")
                    .HasColumnType("text");

                b.Property<string>("DisplayName")
                    .HasColumnType("text");

                b.Property<string>("DisplayNames")
                    .HasColumnType("text");

                b.Property<string>("Name")
                    .HasMaxLength(200)
                    .HasColumnType("character varying(200)");

                b.Property<string>("Properties")
                    .HasColumnType("text");

                b.Property<string>("Resources")
                    .HasColumnType("text");

                b.HasKey("Id");

                b.HasIndex("Name")
                    .IsUnique();

                b.ToTable("OpenIddictScopes", (string)null);
            });

        modelBuilder.Entity("OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreToken", b =>
            {
                b.Property<string>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("text");

                b.Property<string>("ApplicationId")
                    .HasColumnType("text");

                b.Property<string>("AuthorizationId")
                    .HasColumnType("text");

                b.Property<string>("ConcurrencyToken")
                    .IsConcurrencyToken()
                    .HasMaxLength(50)
                    .HasColumnType("character varying(50)");

                b.Property<DateTime?>("CreationDate")
                    .HasColumnType("timestamp with time zone");

                b.Property<DateTime?>("ExpirationDate")
                    .HasColumnType("timestamp with time zone");

                b.Property<string>("Payload")
                    .HasColumnType("text");

                b.Property<string>("Properties")
                    .HasColumnType("text");

                b.Property<DateTime?>("RedemptionDate")
                    .HasColumnType("timestamp with time zone");

                b.Property<string>("ReferenceId")
                    .HasMaxLength(100)
                    .HasColumnType("character varying(100)");

                b.Property<string>("Status")
                    .HasMaxLength(50)
                    .HasColumnType("character varying(50)");

                b.Property<string>("Subject")
                    .HasMaxLength(400)
                    .HasColumnType("character varying(400)");

                b.Property<string>("Type")
                    .HasMaxLength(150)
                    .HasColumnType("character varying(150)");

                b.HasKey("Id");

                b.HasIndex("AuthorizationId");

                b.HasIndex("ReferenceId")
                    .IsUnique();

                b.HasIndex("ApplicationId", "Status", "Subject", "Type");

                b.ToTable("OpenIddictTokens", (string)null);
            });

        modelBuilder.Entity("Huzstudio.Platform.Identity.PublicApi.AccountChallenge", b =>
            {
                b.HasOne("Huzstudio.Platform.Identity.PublicApi.PublicUser", null)
                    .WithMany()
                    .HasForeignKey("UserId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();
            });

        modelBuilder.Entity("Huzstudio.Platform.Identity.PublicApi.ConfirmationOutbox", b =>
            {
                b.HasOne("Huzstudio.Platform.Identity.PublicApi.PublicUser", null)
                    .WithMany()
                    .HasForeignKey("UserId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();
            });

        modelBuilder.Entity("Huzstudio.Platform.Identity.PublicApi.PublicProfile", b =>
            {
                b.HasOne("Huzstudio.Platform.Identity.PublicApi.PublicUser", null)
                    .WithOne()
                    .HasForeignKey("Huzstudio.Platform.Identity.PublicApi.PublicProfile", "UserId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();
            });

        modelBuilder.Entity("Huzstudio.Platform.Identity.PublicApi.PublicSession", b =>
            {
                b.HasOne("Huzstudio.Platform.Identity.PublicApi.PublicUser", null)
                    .WithMany()
                    .HasForeignKey("UserId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();
            });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRoleClaim<string>", b =>
            {
                b.HasOne("Microsoft.AspNetCore.Identity.IdentityRole", null)
                    .WithMany()
                    .HasForeignKey("RoleId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();
            });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserClaim<string>", b =>
            {
                b.HasOne("Huzstudio.Platform.Identity.PublicApi.PublicUser", null)
                    .WithMany()
                    .HasForeignKey("UserId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();
            });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserLogin<string>", b =>
            {
                b.HasOne("Huzstudio.Platform.Identity.PublicApi.PublicUser", null)
                    .WithMany()
                    .HasForeignKey("UserId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();
            });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserRole<string>", b =>
            {
                b.HasOne("Microsoft.AspNetCore.Identity.IdentityRole", null)
                    .WithMany()
                    .HasForeignKey("RoleId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();

                b.HasOne("Huzstudio.Platform.Identity.PublicApi.PublicUser", null)
                    .WithMany()
                    .HasForeignKey("UserId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();
            });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserToken<string>", b =>
            {
                b.HasOne("Huzstudio.Platform.Identity.PublicApi.PublicUser", null)
                    .WithMany()
                    .HasForeignKey("UserId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();
            });

        modelBuilder.Entity("OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreAuthorization", b =>
            {
                b.HasOne("OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreApplication", "Application")
                    .WithMany("Authorizations")
                    .HasForeignKey("ApplicationId");

                b.Navigation("Application");
            });

        modelBuilder.Entity("OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreToken", b =>
            {
                b.HasOne("OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreApplication", "Application")
                    .WithMany("Tokens")
                    .HasForeignKey("ApplicationId");

                b.HasOne("OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreAuthorization", "Authorization")
                    .WithMany("Tokens")
                    .HasForeignKey("AuthorizationId");

                b.Navigation("Application");

                b.Navigation("Authorization");
            });

        modelBuilder.Entity("OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreApplication", b =>
            {
                b.Navigation("Authorizations");

                b.Navigation("Tokens");
            });

        modelBuilder.Entity("OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreAuthorization", b =>
            {
                b.Navigation("Tokens");
            });
#pragma warning restore 612, 618
    }
}
