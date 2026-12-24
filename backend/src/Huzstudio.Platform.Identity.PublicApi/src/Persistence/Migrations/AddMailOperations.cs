using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Huzstudio.Platform.Identity.PublicApi;

/// <inheritdoc />
[DbContext(typeof(PublicIdentityDbContext))]
[Migration("20261024155705_AddMailOperations")]
public class AddMailOperations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "MailMessages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                BatchId = table.Column<Guid>(type: "uuid", nullable: true),
                RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                UserId = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                Recipient = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                Subject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Purpose = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                ProtectedBody = table.Column<string>(type: "character varying(32768)", maxLength: 32768, nullable: true),
                ActorId = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: true),
                LastError = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                Attempts = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                NextAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                AcceptedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Version = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MailMessages", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_MailMessages_BatchId",
            table: "MailMessages",
            column: "BatchId");

        migrationBuilder.CreateIndex(
            name: "IX_MailMessages_CreatedAt_Id",
            table: "MailMessages",
            columns: new[] { "CreatedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_MailMessages_Status_NextAttemptAt",
            table: "MailMessages",
            columns: new[] { "Status", "NextAttemptAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MailMessages");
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
                    .HasMaxLength(32)
                    .HasColumnType("character varying(32)");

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

        modelBuilder.Entity("Huzstudio.Platform.Identity.PublicApi.MailMessage", b =>
            {
                b.Property<Guid>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("uuid");

                b.Property<DateTimeOffset?>("AcceptedAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<string>("ActorId")
                    .HasMaxLength(36)
                    .HasColumnType("character varying(36)");

                b.Property<int>("Attempts")
                    .HasColumnType("integer");

                b.Property<Guid?>("BatchId")
                    .HasColumnType("uuid");

                b.Property<DateTimeOffset>("CreatedAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<DateTimeOffset>("ExpiresAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<string>("LastError")
                    .HasMaxLength(64)
                    .HasColumnType("character varying(64)");

                b.Property<DateTimeOffset>("NextAttemptAt")
                    .HasColumnType("timestamp with time zone");

                b.Property<string>("ProtectedBody")
                    .HasMaxLength(32768)
                    .HasColumnType("character varying(32768)");

                b.Property<string>("Purpose")
                    .IsRequired()
                    .HasMaxLength(32)
                    .HasColumnType("character varying(32)");

                b.Property<string>("Recipient")
                    .IsRequired()
                    .HasMaxLength(254)
                    .HasColumnType("character varying(254)");

                b.Property<string>("RequestHash")
                    .HasMaxLength(64)
                    .HasColumnType("character varying(64)");

                b.Property<string>("Status")
                    .IsRequired()
                    .HasMaxLength(16)
                    .HasColumnType("character varying(16)");

                b.Property<string>("Subject")
                    .IsRequired()
                    .HasMaxLength(200)
                    .HasColumnType("character varying(200)");

                b.Property<string>("UserId")
                    .IsRequired()
                    .HasMaxLength(36)
                    .HasColumnType("character varying(36)");

                b.Property<Guid>("Version")
                    .IsConcurrencyToken()
                    .HasColumnType("uuid");

                b.HasKey("Id");

                b.HasIndex("BatchId");

                b.HasIndex("CreatedAt", "Id");

                b.HasIndex("Status", "NextAttemptAt");

                b.ToTable("MailMessages");
            });

        modelBuilder.Entity("Huzstudio.Platform.Identity.PublicApi.ManagementCommandReceipt", b =>
            {
                b.Property<string>("Id")
                    .HasMaxLength(64)
                    .HasColumnType("character varying(64)");

                b.Property<DateTimeOffset>("CreatedAt")
                    .HasColumnType("timestamp with time zone");

                b.HasKey("Id");

                b.HasIndex("CreatedAt");

                b.ToTable("ManagementReceipts");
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

                b.Property<long?>("AdministrativeAreaId")
                    .HasColumnType("bigint");

                b.Property<long?>("AdministrativeDistrictId")
                    .HasColumnType("bigint");

                b.Property<DateOnly?>("BirthDate")
                    .HasColumnType("date");

                b.Property<long?>("CountryId")
                    .HasColumnType("bigint");

                b.Property<string>("FirstName")
                    .IsRequired()
                    .HasMaxLength(100)
                    .HasColumnType("character varying(100)");

                b.Property<string>("LastName")
                    .IsRequired()
                    .HasMaxLength(100)
                    .HasColumnType("character varying(100)");

                b.Property<string>("LegacyCity")
                    .HasMaxLength(100)
                    .HasColumnType("character varying(100)")
                    .HasColumnName("City");

                b.Property<string>("LegacyCountryCode")
                    .HasMaxLength(2)
                    .HasColumnType("character varying(2)")
                    .HasColumnName("CountryCode");

                b.Property<string>("LegacyDistrict")
                    .HasMaxLength(100)
                    .HasColumnType("character varying(100)")
                    .HasColumnName("District");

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

                b.ToTable("Profiles", t =>
                    {
                        t.HasCheckConstraint("CK_ProfileLocationHierarchy", "(\"AdministrativeAreaId\" IS NULL OR \"CountryId\" IS NOT NULL) AND (\"AdministrativeDistrictId\" IS NULL OR (\"CountryId\" IS NOT NULL AND \"AdministrativeAreaId\" IS NOT NULL))");

                        t.HasCheckConstraint("CK_ProfileLocationIdsPositive", "(\"CountryId\" IS NULL OR \"CountryId\" > 0) AND (\"AdministrativeAreaId\" IS NULL OR \"AdministrativeAreaId\" > 0) AND (\"AdministrativeDistrictId\" IS NULL OR \"AdministrativeDistrictId\" > 0)");
                    });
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

                b.HasIndex(new[] { "NormalizedEmail" }, "IX_PublicUsers_NormalizedEmail_Prefix");

                NpgsqlIndexBuilderExtensions.HasOperators(b.HasIndex(new[] { "NormalizedEmail" }, "IX_PublicUsers_NormalizedEmail_Prefix"), new[] { "varchar_pattern_ops" });

                b.ToTable("AspNetUsers", (string)null);
            });

        modelBuilder.Entity("Huzstudio.Platform.Identity.PublicApi.PublicUserManagementAudit", b =>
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

                b.Property<string>("UserId")
                    .IsRequired()
                    .HasMaxLength(36)
                    .HasColumnType("character varying(36)");

                b.HasKey("Id");

                b.HasIndex("OccurredAt");

                b.ToTable("ManagementAudit");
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
