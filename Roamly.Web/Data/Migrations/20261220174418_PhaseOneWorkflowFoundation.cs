using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class PhaseOneWorkflowFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey("FK_CustomPackageOffers_Conversations_Package", "CustomPackageOffers", "roamly");

            migrationBuilder.DropForeignKey(
                name: "FK__Conversat__Packa__7A3223E8",
                schema: "roamly",
                table: "Conversations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Conversations_1",
                schema: "roamly",
                table: "Conversations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Conversations_2",
                schema: "roamly",
                table: "Conversations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Accounts_2",
                schema: "roamly",
                table: "Accounts");

            migrationBuilder.AlterColumn<Guid>(
                name: "PackageId",
                schema: "roamly",
                table: "Conversations",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<Guid>(
                name: "AccountReviewId",
                schema: "roamly",
                table: "Conversations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "HostingRequestId",
                schema: "roamly",
                table: "Conversations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AccountReviews",
                schema: "roamly",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    DecidedUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountReviews", x => x.Id);
                    table.CheckConstraint("CK_AccountReviews_Decision", "(Status = 'Pending' AND ReviewerId IS NULL AND DecidedUtc IS NULL) OR (Status IN ('Approved','Rejected') AND ReviewerId IS NOT NULL AND DecidedUtc IS NOT NULL AND (Status <> 'Rejected' OR LEN(TRIM(ISNULL(Reason, ''))) > 0))");
                    table.ForeignKey(
                        name: "FK_AccountReviews_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK_AccountReviews_Accounts_ReviewerId",
                        column: x => x.ReviewerId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUsers_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                });

            migrationBuilder.CreateTable(
                name: "BookingPayouts",
                schema: "roamly",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BeneficiaryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AmountMinor = table.Column<long>(type: "bigint", nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TransferKey = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ProviderReference = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    SettledUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingPayouts", x => x.Id);
                    table.CheckConstraint("CK_BookingPayouts_Settlement", "AmountMinor > 0 AND Status IN ('Pending','Processing','Settled','Failed','Reversed') AND (Status NOT IN ('Settled','Reversed') OR (SettledUtc IS NOT NULL AND ProviderReference IS NOT NULL))");
                    table.ForeignKey(
                        name: "FK_BookingPayouts_Accounts_BeneficiaryId",
                        column: x => x.BeneficiaryId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK_BookingPayouts_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalSchema: "roamly",
                        principalTable: "Bookings",
                        principalColumn: "BookingId");
                    table.ForeignKey(
                        name: "FK_BookingPayouts_Currencies_CurrencyCode",
                        column: x => x.CurrencyCode,
                        principalSchema: "roamly",
                        principalTable: "Currencies",
                        principalColumn: "Code");
                });

            migrationBuilder.CreateTable(
                name: "BookingRevisions",
                schema: "roamly",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProposedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TermsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    DecidedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingRevisions", x => x.Id);
                    table.CheckConstraint("CK_BookingRevisions_Decision", "(Status = 'Pending' AND DecidedUtc IS NULL) OR (Status IN ('Accepted','Declined') AND DecidedUtc IS NOT NULL)");
                    table.CheckConstraint("CK_BookingRevisions_Terms", "ISJSON(TermsJson) = 1");
                    table.ForeignKey(
                        name: "FK_BookingRevisions_Accounts_ProposedById",
                        column: x => x.ProposedById,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK_BookingRevisions_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalSchema: "roamly",
                        principalTable: "Bookings",
                        principalColumn: "BookingId");
                });

            migrationBuilder.CreateTable(
                name: "LocalHostProfiles",
                schema: "roamly",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlaceId = table.Column<int>(type: "int", nullable: false),
                    TraditionalDishes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ProfileNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LocalHostProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LocalHostProfiles_Accounts_Id",
                        column: x => x.Id,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK_LocalHostProfiles_Places_PlaceId",
                        column: x => x.PlaceId,
                        principalSchema: "roamly",
                        principalTable: "Places",
                        principalColumn: "PlaceId");
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                schema: "roamly",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventKey = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ReadUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SentUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.CheckConstraint("CK_Notifications_Delivery", "Channel IN ('InApp','Email') AND Status IN ('Pending','Sent','Failed') AND ISJSON(PayloadJson) = 1 AND (Status <> 'Sent' OR SentUtc IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_Notifications_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                });

            migrationBuilder.CreateTable(
                name: "TravelerContinuations",
                schema: "roamly",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TravelerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Action = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ExpiresUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConsumedUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TravelerContinuations", x => x.Id);
                    table.CheckConstraint("CK_TravelerContinuations_Action", "Action IN ('SavePlan','StartChat','BookService','BookPackage') AND ISJSON(PayloadJson) = 1");
                    table.CheckConstraint("CK_TravelerContinuations_Expiry", "ExpiresUtc > CreatedUtc AND (ConsumedUtc IS NULL OR (TravelerId IS NOT NULL AND ConsumedUtc >= CreatedUtc AND ConsumedUtc <= ExpiresUtc))");
                    table.ForeignKey(
                        name: "FK_TravelerContinuations_Accounts_TravelerId",
                        column: x => x.TravelerId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HostingRequests",
                schema: "roamly",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StartsUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PartySize = table.Column<short>(type: "smallint", nullable: false),
                    Dish = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    DietaryNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FeeMinor = table.Column<long>(type: "bigint", nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DecisionUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecisionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostingRequests", x => x.Id);
                    table.CheckConstraint("CK_HostingRequests_Decision", "(Status = 'Pending' AND DecisionUtc IS NULL) OR (Status = 'Accepted' AND DecisionUtc IS NOT NULL) OR (Status = 'Rejected' AND DecisionUtc IS NOT NULL AND LEN(TRIM(ISNULL(DecisionReason, ''))) > 0)");
                    table.CheckConstraint("CK_HostingRequests_Terms", "PartySize > 0 AND FeeMinor >= 0 AND SupplierId <> HostId");
                    table.ForeignKey(
                        name: "FK_HostingRequests_Accounts_SupplierId",
                        column: x => x.SupplierId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK_HostingRequests_Currencies_CurrencyCode",
                        column: x => x.CurrencyCode,
                        principalSchema: "roamly",
                        principalTable: "Currencies",
                        principalColumn: "Code");
                    table.ForeignKey(
                        name: "FK_HostingRequests_LocalHostProfiles_HostId",
                        column: x => x.HostId,
                        principalSchema: "roamly",
                        principalTable: "LocalHostProfiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HostingRequests_SupplierServices_ServiceId_SupplierId",
                        columns: x => new { x.ServiceId, x.SupplierId },
                        principalSchema: "roamly",
                        principalTable: "SupplierServices",
                        principalColumns: new[] { "ServiceId", "SupplierId" });
                });

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_AccountReviewId",
                schema: "roamly",
                table: "Conversations",
                column: "AccountReviewId",
                unique: true,
                filter: "[AccountReviewId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_HostingRequestId",
                schema: "roamly",
                table: "Conversations",
                column: "HostingRequestId",
                unique: true,
                filter: "[HostingRequestId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Conversations_1",
                schema: "roamly",
                table: "Conversations",
                sql: "ConversationKind IN ('ServiceInquiry','PackageInquiry','Coordination','Friends','HostRequest','AccountReview')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Conversations_2",
                schema: "roamly",
                table: "Conversations",
                sql: "(ConversationKind = 'ServiceInquiry' AND ServiceId IS NOT NULL AND PackageId IS NULL AND RequestId IS NULL AND HostingRequestId IS NULL AND AccountReviewId IS NULL) OR (ConversationKind = 'PackageInquiry' AND ServiceId IS NULL AND PackageId IS NOT NULL AND RequestId IS NULL AND HostingRequestId IS NULL AND AccountReviewId IS NULL) OR (ConversationKind = 'Coordination' AND ServiceId IS NULL AND PackageId IS NULL AND RequestId IS NOT NULL AND HostingRequestId IS NULL AND AccountReviewId IS NULL) OR (ConversationKind = 'HostRequest' AND ServiceId IS NULL AND PackageId IS NULL AND RequestId IS NULL AND HostingRequestId IS NOT NULL AND AccountReviewId IS NULL) OR (ConversationKind = 'AccountReview' AND ServiceId IS NULL AND PackageId IS NULL AND RequestId IS NULL AND HostingRequestId IS NULL AND AccountReviewId IS NOT NULL) OR (ConversationKind = 'Friends' AND ServiceId IS NULL AND PackageId IS NULL AND RequestId IS NULL AND HostingRequestId IS NULL AND AccountReviewId IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Accounts_2",
                schema: "roamly",
                table: "Accounts",
                sql: "RoleCode IN ('Admin','Traveler','Supplier','Agency','Host')");

            migrationBuilder.CreateIndex(
                name: "IX_AccountReviews_AccountId",
                schema: "roamly",
                table: "AccountReviews",
                column: "AccountId",
                unique: true,
                filter: "Status = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_AccountReviews_ReviewerId",
                schema: "roamly",
                table: "AccountReviews",
                column: "ReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_AccountId",
                table: "AspNetUsers",
                column: "AccountId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BookingPayouts_BeneficiaryId",
                schema: "roamly",
                table: "BookingPayouts",
                column: "BeneficiaryId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingPayouts_BookingId",
                schema: "roamly",
                table: "BookingPayouts",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingPayouts_CurrencyCode",
                schema: "roamly",
                table: "BookingPayouts",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_BookingPayouts_TransferKey",
                schema: "roamly",
                table: "BookingPayouts",
                column: "TransferKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookingRevisions_BookingId",
                schema: "roamly",
                table: "BookingRevisions",
                column: "BookingId",
                unique: true,
                filter: "Status = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_BookingRevisions_ProposedById",
                schema: "roamly",
                table: "BookingRevisions",
                column: "ProposedById");

            migrationBuilder.CreateIndex(
                name: "IX_HostingRequests_CurrencyCode",
                schema: "roamly",
                table: "HostingRequests",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_HostingRequests_HostId_StartsUtc",
                schema: "roamly",
                table: "HostingRequests",
                columns: new[] { "HostId", "StartsUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_HostingRequests_ServiceId_SupplierId",
                schema: "roamly",
                table: "HostingRequests",
                columns: new[] { "ServiceId", "SupplierId" });

            migrationBuilder.CreateIndex(
                name: "IX_HostingRequests_SupplierId",
                schema: "roamly",
                table: "HostingRequests",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_LocalHostProfiles_PlaceId",
                schema: "roamly",
                table: "LocalHostProfiles",
                column: "PlaceId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_AccountId_EventKey_Channel",
                schema: "roamly",
                table: "Notifications",
                columns: new[] { "AccountId", "EventKey", "Channel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TravelerContinuations_ExpiresUtc",
                schema: "roamly",
                table: "TravelerContinuations",
                column: "ExpiresUtc");

            migrationBuilder.CreateIndex(
                name: "IX_TravelerContinuations_TravelerId",
                schema: "roamly",
                table: "TravelerContinuations",
                column: "TravelerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Conversations_AccountReviews_AccountReviewId",
                schema: "roamly",
                table: "Conversations",
                column: "AccountReviewId",
                principalSchema: "roamly",
                principalTable: "AccountReviews",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Conversations_HostingRequests_HostingRequestId",
                schema: "roamly",
                table: "Conversations",
                column: "HostingRequestId",
                principalSchema: "roamly",
                principalTable: "HostingRequests",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK__Conversat__Packa__7A3223E8",
                schema: "roamly",
                table: "Conversations",
                column: "PackageId",
                principalSchema: "roamly",
                principalTable: "AgencyPackages",
                principalColumn: "PackageId");

            migrationBuilder.AddForeignKey(
                name: "FK_CustomPackageOffers_Conversations_Package", schema: "roamly", table: "CustomPackageOffers",
                columns: new[] { "ConversationId", "PackageId" }, principalSchema: "roamly",
                principalTable: "Conversations", principalColumns: new[] { "ConversationId", "PackageId" });

            migrationBuilder.Sql("""
                EXEC(N'CREATE TRIGGER roamly.TR_HostingRequests_Decision ON roamly.HostingRequests AFTER INSERT, UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM deleted d LEFT JOIN inserted i ON i.Id = d.Id WHERE d.Status <> ''Pending'' AND (i.Id IS NULL OR EXISTS (
                        SELECT d.SupplierId, d.HostId, d.ServiceId, d.StartsUtc, d.PartySize, d.Dish, d.DietaryNotes, d.FeeMinor, d.CurrencyCode, d.Status, d.DecisionUtc, d.DecisionReason
                        EXCEPT
                        SELECT i.SupplierId, i.HostId, i.ServiceId, i.StartsUtc, i.PartySize, i.Dish, i.DietaryNotes, i.FeeMinor, i.CurrencyCode, i.Status, i.DecisionUtc, i.DecisionReason)))
                        THROW 51040, ''A decided hosting request is immutable.'', 1;
                    IF EXISTS (SELECT 1 FROM inserted i JOIN roamly.Accounts s ON s.AccountId = i.SupplierId JOIN roamly.Accounts h ON h.AccountId = i.HostId
                       WHERE s.RoleCode <> ''Supplier'' OR h.RoleCode <> ''Host'' OR NOT EXISTS (SELECT 1 FROM roamly.AccountReviews r WHERE r.AccountId = i.HostId AND r.Status = ''Approved''))
                        THROW 51041, ''A hosting request requires a supplier and an approved host.'', 1;
                END');
                """);

            migrationBuilder.Sql("""
                EXEC(N'CREATE TRIGGER roamly.TR_BookingRevisions_Decision ON roamly.BookingRevisions AFTER INSERT, UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM deleted d LEFT JOIN inserted i ON i.Id = d.Id WHERE d.Status <> ''Pending'' AND (i.Id IS NULL OR EXISTS (
                       SELECT d.BookingId, d.ProposedById, d.TermsJson, d.Reason, d.Status, d.CreatedUtc, d.DecidedUtc
                       EXCEPT
                       SELECT i.BookingId, i.ProposedById, i.TermsJson, i.Reason, i.Status, i.CreatedUtc, i.DecidedUtc)))
                       THROW 51042, ''A decided booking revision is immutable.'', 1;
                    IF EXISTS (SELECT 1 FROM inserted i JOIN roamly.Bookings b ON b.BookingId = i.BookingId WHERE i.ProposedById <> b.PartnerId)
                       THROW 51043, ''Only the responsible partner may propose a replacement.'', 1;
                END');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey("FK_CustomPackageOffers_Conversations_Package", "CustomPackageOffers", "roamly");

            migrationBuilder.DropForeignKey(
                name: "FK_Conversations_AccountReviews_AccountReviewId",
                schema: "roamly",
                table: "Conversations");

            migrationBuilder.DropForeignKey(
                name: "FK_Conversations_HostingRequests_HostingRequestId",
                schema: "roamly",
                table: "Conversations");

            migrationBuilder.DropForeignKey(
                name: "FK__Conversat__Packa__7A3223E8",
                schema: "roamly",
                table: "Conversations");

            migrationBuilder.DropTable(
                name: "AccountReviews",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "BookingPayouts",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "BookingRevisions",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "HostingRequests",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "Notifications",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "TravelerContinuations",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "LocalHostProfiles",
                schema: "roamly");

            migrationBuilder.DropIndex(
                name: "IX_Conversations_AccountReviewId",
                schema: "roamly",
                table: "Conversations");

            migrationBuilder.DropIndex(
                name: "IX_Conversations_HostingRequestId",
                schema: "roamly",
                table: "Conversations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Conversations_1",
                schema: "roamly",
                table: "Conversations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Conversations_2",
                schema: "roamly",
                table: "Conversations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Accounts_2",
                schema: "roamly",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "AccountReviewId",
                schema: "roamly",
                table: "Conversations");

            migrationBuilder.DropColumn(
                name: "HostingRequestId",
                schema: "roamly",
                table: "Conversations");

            migrationBuilder.AlterColumn<Guid>(
                name: "PackageId",
                schema: "roamly",
                table: "Conversations",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Conversations_1",
                schema: "roamly",
                table: "Conversations",
                sql: "ConversationKind IN ('ServiceInquiry','PackageInquiry','Coordination','Friends')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Conversations_2",
                schema: "roamly",
                table: "Conversations",
                sql: "(ConversationKind = 'ServiceInquiry' AND ServiceId IS NOT NULL AND PackageId IS NULL AND RequestId IS NULL) OR (ConversationKind = 'PackageInquiry' AND PackageId IS NOT NULL AND ServiceId IS NULL AND RequestId IS NULL) OR (ConversationKind = 'Coordination' AND RequestId IS NOT NULL AND ServiceId IS NULL AND PackageId IS NULL) OR (ConversationKind = 'Friends' AND ServiceId IS NULL AND PackageId IS NULL AND RequestId IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Accounts_2",
                schema: "roamly",
                table: "Accounts",
                sql: "RoleCode IN ('Admin','Traveler','Supplier','Agency')");

            migrationBuilder.AddForeignKey(
                name: "FK__Conversat__Packa__7A3223E8",
                schema: "roamly",
                table: "Conversations",
                column: "PackageId",
                principalSchema: "roamly",
                principalTable: "AgencyPackages",
                principalColumn: "PackageId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CustomPackageOffers_Conversations_Package", schema: "roamly", table: "CustomPackageOffers",
                columns: new[] { "ConversationId", "PackageId" }, principalSchema: "roamly",
                principalTable: "Conversations", principalColumns: new[] { "ConversationId", "PackageId" });
        }
    }
}
