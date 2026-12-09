using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialRoamly : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "roamly");

            migrationBuilder.CreateTable(
                name: "Categories",
                schema: "roamly",
                columns: table => new
                {
                    CategoryId = table.Column<byte>(type: "tinyint", nullable: false),
                    Code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    EnglishName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ArabicName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Categori__19093A0BD6505BC6", x => x.CategoryId);
                });

            migrationBuilder.CreateTable(
                name: "Currencies",
                schema: "roamly",
                columns: table => new
                {
                    Code = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    MinorUnitDigits = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Currenci__A25C5AA6D51F2833", x => x.Code);
                    table.CheckConstraint("CK_Currencies_1", "MinorUnitDigits BETWEEN 0 AND 4");
                });

            migrationBuilder.CreateTable(
                name: "Places",
                schema: "roamly",
                columns: table => new
                {
                    PlaceId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Slug = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: false),
                    EnglishName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ArabicName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Governorate = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Places__D5222B6E612E7185", x => x.PlaceId);
                });

            migrationBuilder.CreateTable(
                name: "ServiceBranches",
                schema: "roamly",
                columns: table => new
                {
                    BranchId = table.Column<short>(type: "smallint", nullable: false),
                    CategoryId = table.Column<byte>(type: "tinyint", nullable: false),
                    Code = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false),
                    EnglishName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ArabicName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ServiceB__A1682FC5F50D3294", x => x.BranchId);
                    table.ForeignKey(
                        name: "FK__ServiceBr__Categ__778AC167",
                        column: x => x.CategoryId,
                        principalSchema: "roamly",
                        principalTable: "Categories",
                        principalColumn: "CategoryId");
                });

            migrationBuilder.CreateTable(
                name: "Accounts",
                schema: "roamly",
                columns: table => new
                {
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    Phone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    HomeLocation = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    AvatarStorageKey = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    PreferredLanguage = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false, defaultValue: "en"),
                    PreferredCurrency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: true),
                    FreePlanUsedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    DisplayName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true, computedColumnSql: "(upper(ltrim(rtrim([Email]))))", stored: true),
                    RoleCode = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    IsSuspended = table.Column<bool>(type: "bit", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Accounts__349DA5A6CF90B392", x => x.AccountId);
                    table.CheckConstraint("CK_Accounts_1", "PreferredLanguage IN ('ar','en')");
                    table.CheckConstraint("CK_Accounts_2", "RoleCode IN ('Admin','Traveler','Supplier','Agency')");
                    table.ForeignKey(
                        name: "FK__Accounts__Prefer__5165187F",
                        column: x => x.PreferredCurrency,
                        principalSchema: "roamly",
                        principalTable: "Currencies",
                        principalColumn: "Code");
                });

            migrationBuilder.CreateTable(
                name: "Plans",
                schema: "roamly",
                columns: table => new
                {
                    PlanCode = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    AudienceRole = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    PeriodMonths = table.Column<byte>(type: "tinyint", nullable: true),
                    TripCredits = table.Column<short>(type: "smallint", nullable: true),
                    IsRegistration = table.Column<bool>(type: "bit", nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    PriceMinor = table.Column<long>(type: "bigint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Plans__DDC8069AE134A8CF", x => x.PlanCode);
                    table.CheckConstraint("CK_Plans_1", "AudienceRole IN ('Traveler','Supplier','Agency')");
                    table.CheckConstraint("CK_Plans_2", "PeriodMonths IN (1, 12)");
                    table.CheckConstraint("CK_Plans_3", "TripCredits > 0");
                    table.CheckConstraint("CK_Plans_4", "PriceMinor >= 0");
                    table.CheckConstraint("CK_Plans_5", "(IsRegistration = 1 AND AudienceRole IN ('Supplier','Agency') AND PeriodMonths IS NULL AND TripCredits IS NULL) OR (IsRegistration = 0 AND PeriodMonths IS NOT NULL AND TripCredits IS NULL) OR (IsRegistration = 0 AND AudienceRole = 'Traveler' AND PeriodMonths IS NULL AND TripCredits IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK__Plans__CurrencyC__628FA481",
                        column: x => x.CurrencyCode,
                        principalSchema: "roamly",
                        principalTable: "Currencies",
                        principalColumn: "Code");
                });

            migrationBuilder.CreateTable(
                name: "Friendships",
                schema: "roamly",
                columns: table => new
                {
                    RequesterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AddresseeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    PairLow = table.Column<Guid>(type: "uniqueidentifier", nullable: false, computedColumnSql: "(case when [RequesterId]<[AddresseeId] then [RequesterId] else [AddresseeId] end)", stored: true),
                    PairHigh = table.Column<Guid>(type: "uniqueidentifier", nullable: false, computedColumnSql: "(case when [RequesterId]<[AddresseeId] then [AddresseeId] else [RequesterId] end)", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Friendsh__EE7D247824ACE87D", x => new { x.RequesterId, x.AddresseeId });
                    table.CheckConstraint("CK_Friendships_1", "Status IN ('Pending','Accepted','Declined')");
                    table.CheckConstraint("CK_Friendships_2", "RequesterId <> AddresseeId");
                    table.ForeignKey(
                        name: "FK__Friendshi__Addre__6CD828CA",
                        column: x => x.AddresseeId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK__Friendshi__Reque__6BE40491",
                        column: x => x.RequesterId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                });

            migrationBuilder.CreateTable(
                name: "PartnerProfiles",
                schema: "roamly",
                columns: table => new
                {
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContactPhone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    LicenseStorageKey = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ReviewedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReviewedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    BusinessName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    RegistrationNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ReviewStatus = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "Pending"),
                    OnboardingCompletedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    SubmittedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__PartnerP__349DA5A6EE7619DC", x => x.AccountId);
                    table.CheckConstraint("CK_PartnerProfiles_1", "ReviewStatus IN ('Pending','NeedsInformation','Approved','Rejected')");
                    table.CheckConstraint("CK_PartnerProfiles_2", "OnboardingCompletedUtc IS NULL OR ReviewStatus = 'Approved'");
                    table.ForeignKey(
                        name: "FK__PartnerPr__Accou__571DF1D5",
                        column: x => x.AccountId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK__PartnerPr__Revie__5812160E",
                        column: x => x.ReviewedBy,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                });

            migrationBuilder.CreateTable(
                name: "TripPlans",
                schema: "roamly",
                columns: table => new
                {
                    TripPlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    Origin = table.Column<string>(type: "varchar(8)", unicode: false, maxLength: 8, nullable: false, defaultValue: "Local"),
                    ArrivalDetails = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Preferences = table.Column<string>(type: "nvarchar(1200)", maxLength: 1200, nullable: true),
                    TravelerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Travelers = table.Column<short>(type: "smallint", nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: true),
                    BudgetMinor = table.Column<long>(type: "bigint", nullable: true),
                    SavedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__TripPlan__6F13E807D157DC42", x => x.TripPlanId);
                    table.CheckConstraint("CK_TripPlans_1", "Origin IN ('Local','Inbound')");
                    table.CheckConstraint("CK_TripPlans_2", "Travelers > 0");
                    table.CheckConstraint("CK_TripPlans_3", "BudgetMinor >= 0");
                    table.CheckConstraint("CK_TripPlans_4", "EndDate IS NULL OR StartDate IS NULL OR EndDate >= StartDate");
                    table.ForeignKey(
                        name: "FK__TripPlans__Curre__57DD0BE4",
                        column: x => x.CurrencyCode,
                        principalSchema: "roamly",
                        principalTable: "Currencies",
                        principalColumn: "Code");
                    table.ForeignKey(
                        name: "FK__TripPlans__Trave__55F4C372",
                        column: x => x.TravelerId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                });

            migrationBuilder.CreateTable(
                name: "PlanPurchases",
                schema: "roamly",
                columns: table => new
                {
                    PurchaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    StartsUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    EndsUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    CreditsRemaining = table.Column<short>(type: "smallint", nullable: true),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlanCode = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    ChargeKind = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    AmountMinor = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    PaymentReference = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    PaidUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__PlanPurc__6B0A6BBE586E8984", x => x.PurchaseId);
                    table.CheckConstraint("CK_PlanPurchases_1", "CreditsRemaining >= 0");
                    table.CheckConstraint("CK_PlanPurchases_2", "ChargeKind IN ('Registration','Subscription','TripCredit')");
                    table.CheckConstraint("CK_PlanPurchases_3", "AmountMinor >= 0");
                    table.CheckConstraint("CK_PlanPurchases_4", "Status IN ('Pending','Paid','Failed','Refunded')");
                    table.CheckConstraint("CK_PlanPurchases_5", "Status <> 'Paid' OR (PaidUtc IS NOT NULL AND ( (ChargeKind = 'Registration' AND StartsUtc IS NULL AND EndsUtc IS NULL AND CreditsRemaining IS NULL) OR (ChargeKind = 'Subscription' AND StartsUtc IS NOT NULL AND EndsUtc IS NOT NULL AND EndsUtc > StartsUtc AND CreditsRemaining IS NULL) OR (ChargeKind = 'TripCredit' AND StartsUtc IS NOT NULL AND EndsUtc IS NULL AND CreditsRemaining IS NOT NULL) ))");
                    table.ForeignKey(
                        name: "FK__PlanPurch__Accou__6A30C649",
                        column: x => x.AccountId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK__PlanPurch__Curre__6D0D32F4",
                        column: x => x.CurrencyCode,
                        principalSchema: "roamly",
                        principalTable: "Currencies",
                        principalColumn: "Code");
                    table.ForeignKey(
                        name: "FK__PlanPurch__PlanC__6B24EA82",
                        column: x => x.PlanCode,
                        principalSchema: "roamly",
                        principalTable: "Plans",
                        principalColumn: "PlanCode");
                });

            migrationBuilder.CreateTable(
                name: "AgencyPackages",
                schema: "roamly",
                columns: table => new
                {
                    PackageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    AgencyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    PlaceId = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Capacity = table.Column<short>(type: "smallint", nullable: true),
                    Audience = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: true),
                    MeetingPoint = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    EndPoint = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Accommodation = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Transport = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Includes = table.Column<string>(type: "nvarchar(1200)", maxLength: 1200, nullable: true),
                    Excludes = table.Column<string>(type: "nvarchar(1200)", maxLength: 1200, nullable: true),
                    CancellationTerms = table.Column<string>(type: "nvarchar(1200)", maxLength: 1200, nullable: true),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    PriceMinor = table.Column<long>(type: "bigint", nullable: false),
                    HotelCostMinor = table.Column<long>(type: "bigint", nullable: true),
                    TransportCostMinor = table.Column<long>(type: "bigint", nullable: true),
                    OtherCostMinor = table.Column<long>(type: "bigint", nullable: true),
                    Status = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false, defaultValue: "Draft"),
                    UpdatedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__AgencyPa__322035CC1BA7776E", x => x.PackageId);
                    table.UniqueConstraint("AK_AgencyPackages_PackageId_AgencyId", x => new { x.PackageId, x.AgencyId });
                    table.CheckConstraint("CK_AgencyPackages_1", "Capacity > 0");
                    table.CheckConstraint("CK_AgencyPackages_2", "Audience IN ('Local','Inbound','Both')");
                    table.CheckConstraint("CK_AgencyPackages_3", "PriceMinor > 0");
                    table.CheckConstraint("CK_AgencyPackages_4", "HotelCostMinor >= 0");
                    table.CheckConstraint("CK_AgencyPackages_5", "TransportCostMinor >= 0");
                    table.CheckConstraint("CK_AgencyPackages_6", "OtherCostMinor >= 0");
                    table.CheckConstraint("CK_AgencyPackages_7", "Status IN ('Draft','Published','Unpublished','Archived')");
                    table.CheckConstraint("CK_AgencyPackages_8", "EndDate IS NULL OR StartDate IS NULL OR EndDate >= StartDate");
                    table.CheckConstraint("CK_AgencyPackages_9", "Status <> 'Published' OR (StartDate IS NOT NULL AND EndDate IS NOT NULL AND Capacity IS NOT NULL AND Audience IS NOT NULL AND MeetingPoint IS NOT NULL AND EndPoint IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK__AgencyPac__Agenc__1DB06A4F",
                        column: x => x.AgencyId,
                        principalSchema: "roamly",
                        principalTable: "PartnerProfiles",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK__AgencyPac__Curre__2180FB33",
                        column: x => x.CurrencyCode,
                        principalSchema: "roamly",
                        principalTable: "Currencies",
                        principalColumn: "Code");
                    table.ForeignKey(
                        name: "FK__AgencyPac__Place__1EA48E88",
                        column: x => x.PlaceId,
                        principalSchema: "roamly",
                        principalTable: "Places",
                        principalColumn: "PlaceId");
                });

            migrationBuilder.CreateTable(
                name: "Employees",
                schema: "roamly",
                columns: table => new
                {
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    WorkEmail = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    WorkPhone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    QualificationStorageKey = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    LanguageCodes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Employee__7AD04F11987FD57F", x => x.EmployeeId);
                    table.UniqueConstraint("AK_Employees_EmployeeId_SupplierId", x => new { x.EmployeeId, x.SupplierId });
                    table.ForeignKey(
                        name: "FK__Employees__Suppl__00200768",
                        column: x => x.SupplierId,
                        principalSchema: "roamly",
                        principalTable: "PartnerProfiles",
                        principalColumn: "AccountId");
                });

            migrationBuilder.CreateTable(
                name: "SupplierServices",
                schema: "roamly",
                columns: table => new
                {
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    BranchId = table.Column<short>(type: "smallint", nullable: false),
                    PlaceId = table.Column<int>(type: "int", nullable: false),
                    PricingUnit = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false, defaultValue: "Person"),
                    Capacity = table.Column<short>(type: "smallint", nullable: true),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    PriceMinor = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false, defaultValue: "Draft"),
                    HostName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    HeritageDish = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    UpdatedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Supplier__C51BB00AD40B500E", x => x.ServiceId);
                    table.UniqueConstraint("AK_SupplierServices_ServiceId_BranchId_SupplierId", x => new { x.ServiceId, x.BranchId, x.SupplierId });
                    table.UniqueConstraint("AK_SupplierServices_ServiceId_SupplierId", x => new { x.ServiceId, x.SupplierId });
                    table.CheckConstraint("CK_SupplierServices_1", "PricingUnit IN ('Person','Vehicle','Group')");
                    table.CheckConstraint("CK_SupplierServices_2", "Capacity > 0");
                    table.CheckConstraint("CK_SupplierServices_3", "PriceMinor > 0");
                    table.CheckConstraint("CK_SupplierServices_4", "Status IN ('Draft','Published','Unpublished','Archived')");
                    table.ForeignKey(
                        name: "FK__SupplierS__Branc__0B91BA14",
                        column: x => x.BranchId,
                        principalSchema: "roamly",
                        principalTable: "ServiceBranches",
                        principalColumn: "BranchId");
                    table.ForeignKey(
                        name: "FK__SupplierS__Curre__10566F31",
                        column: x => x.CurrencyCode,
                        principalSchema: "roamly",
                        principalTable: "Currencies",
                        principalColumn: "Code");
                    table.ForeignKey(
                        name: "FK__SupplierS__Place__0C85DE4D",
                        column: x => x.PlaceId,
                        principalSchema: "roamly",
                        principalTable: "Places",
                        principalColumn: "PlaceId");
                    table.ForeignKey(
                        name: "FK__SupplierS__Suppl__0A9D95DB",
                        column: x => x.SupplierId,
                        principalSchema: "roamly",
                        principalTable: "PartnerProfiles",
                        principalColumn: "AccountId");
                });

            migrationBuilder.CreateTable(
                name: "TripInterests",
                schema: "roamly",
                columns: table => new
                {
                    TripPlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryId = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__TripInte__CE837BA7788A2BD7", x => new { x.TripPlanId, x.CategoryId });
                    table.ForeignKey(
                        name: "FK__TripInter__Categ__6442E2C9",
                        column: x => x.CategoryId,
                        principalSchema: "roamly",
                        principalTable: "Categories",
                        principalColumn: "CategoryId");
                    table.ForeignKey(
                        name: "FK__TripInter__TripP__634EBE90",
                        column: x => x.TripPlanId,
                        principalSchema: "roamly",
                        principalTable: "TripPlans",
                        principalColumn: "TripPlanId");
                });

            migrationBuilder.CreateTable(
                name: "TripPlanDays",
                schema: "roamly",
                columns: table => new
                {
                    TripPlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DayNumber = table.Column<short>(type: "smallint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(3000)", maxLength: 3000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__TripPlan__9E3C3F628832684C", x => new { x.TripPlanId, x.DayNumber });
                    table.CheckConstraint("CK_TripPlanDays_1", "DayNumber > 0");
                    table.ForeignKey(
                        name: "FK__TripPlanD__TripP__671F4F74",
                        column: x => x.TripPlanId,
                        principalSchema: "roamly",
                        principalTable: "TripPlans",
                        principalColumn: "TripPlanId");
                });

            migrationBuilder.CreateTable(
                name: "TripPlanShares",
                schema: "roamly",
                columns: table => new
                {
                    TripPlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TravelerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Response = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__TripPlan__F97C3BCAAEDCF527", x => new { x.TripPlanId, x.TravelerId });
                    table.CheckConstraint("CK_TripPlanShares_1", "Response IN ('Accepted','Declined')");
                    table.ForeignKey(
                        name: "FK__TripPlanS__Trave__72910220",
                        column: x => x.TravelerId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK__TripPlanS__TripP__719CDDE7",
                        column: x => x.TripPlanId,
                        principalSchema: "roamly",
                        principalTable: "TripPlans",
                        principalColumn: "TripPlanId");
                });

            migrationBuilder.CreateTable(
                name: "TripPlanStops",
                schema: "roamly",
                columns: table => new
                {
                    TripPlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StopNumber = table.Column<short>(type: "smallint", nullable: false),
                    PlaceId = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__TripPlan__C698E68E13CBA307", x => new { x.TripPlanId, x.StopNumber });
                    table.CheckConstraint("CK_TripPlanStops_1", "StopNumber > 0");
                    table.CheckConstraint("CK_TripPlanStops_2", "EndDate IS NULL OR StartDate IS NULL OR EndDate >= StartDate");
                    table.ForeignKey(
                        name: "FK__TripPlanS__Place__5F7E2DAC",
                        column: x => x.PlaceId,
                        principalSchema: "roamly",
                        principalTable: "Places",
                        principalColumn: "PlaceId");
                    table.ForeignKey(
                        name: "FK__TripPlanS__TripP__5D95E53A",
                        column: x => x.TripPlanId,
                        principalSchema: "roamly",
                        principalTable: "TripPlans",
                        principalColumn: "TripPlanId");
                });

            migrationBuilder.CreateTable(
                name: "PackageCategories",
                schema: "roamly",
                columns: table => new
                {
                    PackageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryId = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__PackageC__93B0A66CC654087D", x => new { x.PackageId, x.CategoryId });
                    table.ForeignKey(
                        name: "FK__PackageCa__Categ__2DE6D218",
                        column: x => x.CategoryId,
                        principalSchema: "roamly",
                        principalTable: "Categories",
                        principalColumn: "CategoryId");
                    table.ForeignKey(
                        name: "FK__PackageCa__Packa__2CF2ADDF",
                        column: x => x.PackageId,
                        principalSchema: "roamly",
                        principalTable: "AgencyPackages",
                        principalColumn: "PackageId");
                });

            migrationBuilder.CreateTable(
                name: "PackageDays",
                schema: "roamly",
                columns: table => new
                {
                    PackageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DayNumber = table.Column<short>(type: "smallint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__PackageD__C30FE2A9C7F18724", x => new { x.PackageId, x.DayNumber });
                    table.CheckConstraint("CK_PackageDays_1", "DayNumber > 0");
                    table.ForeignKey(
                        name: "FK__PackageDa__Packa__30C33EC3",
                        column: x => x.PackageId,
                        principalSchema: "roamly",
                        principalTable: "AgencyPackages",
                        principalColumn: "PackageId");
                });

            migrationBuilder.CreateTable(
                name: "PackageStops",
                schema: "roamly",
                columns: table => new
                {
                    PackageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StopNumber = table.Column<short>(type: "smallint", nullable: false),
                    PlaceId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__PackageS__9BAB3B458CDA7D07", x => new { x.PackageId, x.StopNumber });
                    table.CheckConstraint("CK_PackageStops_1", "StopNumber > 0");
                    table.ForeignKey(
                        name: "FK__PackageSt__Packa__3493CFA7",
                        column: x => x.PackageId,
                        principalSchema: "roamly",
                        principalTable: "AgencyPackages",
                        principalColumn: "PackageId");
                    table.ForeignKey(
                        name: "FK__PackageSt__Place__367C1819",
                        column: x => x.PlaceId,
                        principalSchema: "roamly",
                        principalTable: "Places",
                        principalColumn: "PlaceId");
                });

            migrationBuilder.CreateTable(
                name: "EmployeeBranches",
                schema: "roamly",
                columns: table => new
                {
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Employee__30C6CDEDCE84347D", x => new { x.EmployeeId, x.BranchId });
                    table.ForeignKey(
                        name: "FK__EmployeeB__Branc__04E4BC85",
                        column: x => x.BranchId,
                        principalSchema: "roamly",
                        principalTable: "ServiceBranches",
                        principalColumn: "BranchId");
                    table.ForeignKey(
                        name: "FK__EmployeeB__Emplo__03F0984C",
                        column: x => x.EmployeeId,
                        principalSchema: "roamly",
                        principalTable: "Employees",
                        principalColumn: "EmployeeId");
                });

            migrationBuilder.CreateTable(
                name: "OfferMedia",
                schema: "roamly",
                columns: table => new
                {
                    MediaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PackageId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MediaKind = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    SortOrder = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__OfferMed__B2C2B5CF92ED3A13", x => x.MediaId);
                    table.CheckConstraint("CK_OfferMedia_1", "MediaKind IN ('Image','Video')");
                    table.CheckConstraint("CK_OfferMedia_2", "SortOrder >= 0");
                    table.CheckConstraint("CK_OfferMedia_3", "(ServiceId IS NULL AND PackageId IS NOT NULL) OR (ServiceId IS NOT NULL AND PackageId IS NULL)");
                    table.ForeignKey(
                        name: "FK__OfferMedi__Packa__3A4CA8FD",
                        column: x => x.PackageId,
                        principalSchema: "roamly",
                        principalTable: "AgencyPackages",
                        principalColumn: "PackageId");
                    table.ForeignKey(
                        name: "FK__OfferMedi__Servi__395884C4",
                        column: x => x.ServiceId,
                        principalSchema: "roamly",
                        principalTable: "SupplierServices",
                        principalColumn: "ServiceId");
                });

            migrationBuilder.CreateTable(
                name: "CoordinationRequests",
                schema: "roamly",
                columns: table => new
                {
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RequestDetails = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: true),
                    SettledUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    SettlementReference = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    PackageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AgencyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlaceId = table.Column<int>(type: "int", nullable: false),
                    Activity = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    ActivityLocalTime = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    GroupSize = table.Column<short>(type: "smallint", nullable: false),
                    BudgetMinor = table.Column<long>(type: "bigint", nullable: true),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    Status = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: false, defaultValue: "Pending"),
                    QuotedMinor = table.Column<long>(type: "bigint", nullable: true),
                    QuoteExpiresUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AttachedDayNumber = table.Column<short>(type: "smallint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Coordina__33A8517A3DCC4AC3", x => x.RequestId);
                    table.CheckConstraint("CK_CoordinationRequests_1", "GroupSize > 0");
                    table.CheckConstraint("CK_CoordinationRequests_2", "BudgetMinor >= 0");
                    table.CheckConstraint("CK_CoordinationRequests_3", "Status IN ('Pending','NeedsDetails','Quoted','Declined','Confirmed','Cancelled')");
                    table.CheckConstraint("CK_CoordinationRequests_4", "QuotedMinor > 0");
                    table.CheckConstraint("CK_CoordinationRequests_5", "(SettledUtc IS NULL AND SettlementReference IS NULL) OR (SettledUtc IS NOT NULL AND SettlementReference IS NOT NULL AND Status = 'Confirmed')");
                    table.CheckConstraint("CK_CoordinationRequests_6", "AgencyId <> SupplierId");
                    table.CheckConstraint("CK_CoordinationRequests_7", "Status NOT IN ('Quoted','Confirmed') OR (QuotedMinor IS NOT NULL AND QuoteExpiresUtc IS NOT NULL)");
                    table.CheckConstraint("CK_CoordinationRequests_8", "Status <> 'Declined' OR Reason IS NOT NULL");
                    table.CheckConstraint("CK_CoordinationRequests_9", "AttachedDayNumber IS NULL OR Status = 'Confirmed'");
                    table.ForeignKey(
                        name: "FK__Coordinat__Agenc__40F9A68C",
                        column: x => x.AgencyId,
                        principalSchema: "roamly",
                        principalTable: "PartnerProfiles",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK__Coordinat__Curre__45BE5BA9",
                        column: x => x.CurrencyCode,
                        principalSchema: "roamly",
                        principalTable: "Currencies",
                        principalColumn: "Code");
                    table.ForeignKey(
                        name: "FK__Coordinat__Place__42E1EEFE",
                        column: x => x.PlaceId,
                        principalSchema: "roamly",
                        principalTable: "Places",
                        principalColumn: "PlaceId");
                    table.ForeignKey(
                        name: "FK__Coordinat__Suppl__41EDCAC5",
                        column: x => x.SupplierId,
                        principalSchema: "roamly",
                        principalTable: "PartnerProfiles",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK__CoordinationRequ__498EEC8D",
                        columns: x => new { x.PackageId, x.AgencyId },
                        principalSchema: "roamly",
                        principalTable: "AgencyPackages",
                        principalColumns: new[] { "PackageId", "AgencyId" });
                    table.ForeignKey(
                        name: "FK__CoordinationRequ__4A8310C6",
                        columns: x => new { x.PackageId, x.AttachedDayNumber },
                        principalSchema: "roamly",
                        principalTable: "PackageDays",
                        principalColumns: new[] { "PackageId", "DayNumber" });
                    table.ForeignKey(
                        name: "FK__CoordinationRequ__4B7734FF",
                        columns: x => new { x.ServiceId, x.SupplierId },
                        principalSchema: "roamly",
                        principalTable: "SupplierServices",
                        principalColumns: new[] { "ServiceId", "SupplierId" });
                });

            migrationBuilder.CreateTable(
                name: "ServiceEmployees",
                schema: "roamly",
                columns: table => new
                {
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BranchId = table.Column<short>(type: "smallint", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__ServiceE__C2B6B4FBE123F02F", x => new { x.ServiceId, x.EmployeeId });
                    table.ForeignKey(
                        name: "FK__ServiceEmployees__17036CC0",
                        columns: x => new { x.ServiceId, x.BranchId, x.SupplierId },
                        principalSchema: "roamly",
                        principalTable: "SupplierServices",
                        principalColumns: new[] { "ServiceId", "BranchId", "SupplierId" });
                    table.ForeignKey(
                        name: "FK__ServiceEmployees__17F790F9",
                        columns: x => new { x.EmployeeId, x.BranchId },
                        principalSchema: "roamly",
                        principalTable: "EmployeeBranches",
                        principalColumns: new[] { "EmployeeId", "BranchId" });
                    table.ForeignKey(
                        name: "FK__ServiceEmployees__18EBB532",
                        columns: x => new { x.EmployeeId, x.SupplierId },
                        principalSchema: "roamly",
                        principalTable: "Employees",
                        principalColumns: new[] { "EmployeeId", "SupplierId" });
                });

            migrationBuilder.CreateTable(
                name: "Conversations",
                schema: "roamly",
                columns: table => new
                {
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    ConversationKind = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: false),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PackageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StartedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Conversa__C050D877EB6C0758", x => x.ConversationId);
                    table.CheckConstraint("CK_Conversations_1", "ConversationKind IN ('ServiceInquiry','PackageInquiry','Coordination','Friends')");
                    table.CheckConstraint("CK_Conversations_2", "(ConversationKind = 'ServiceInquiry' AND ServiceId IS NOT NULL AND PackageId IS NULL AND RequestId IS NULL) OR (ConversationKind = 'PackageInquiry' AND PackageId IS NOT NULL AND ServiceId IS NULL AND RequestId IS NULL) OR (ConversationKind = 'Coordination' AND RequestId IS NOT NULL AND ServiceId IS NULL AND PackageId IS NULL) OR (ConversationKind = 'Friends' AND ServiceId IS NULL AND PackageId IS NULL AND RequestId IS NULL)");
                    table.ForeignKey(
                        name: "FK__Conversat__Packa__7A3223E8",
                        column: x => x.PackageId,
                        principalSchema: "roamly",
                        principalTable: "AgencyPackages",
                        principalColumn: "PackageId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK__Conversat__Reque__7B264821",
                        column: x => x.RequestId,
                        principalSchema: "roamly",
                        principalTable: "CoordinationRequests",
                        principalColumn: "RequestId");
                    table.ForeignKey(
                        name: "FK__Conversat__Servi__793DFFAF",
                        column: x => x.ServiceId,
                        principalSchema: "roamly",
                        principalTable: "SupplierServices",
                        principalColumn: "ServiceId");
                });

            migrationBuilder.CreateTable(
                name: "ConversationParticipants",
                schema: "roamly",
                columns: table => new
                {
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HiddenUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    LastReadUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Conversa__B319022D2C98C526", x => new { x.ConversationId, x.AccountId });
                    table.ForeignKey(
                        name: "FK__Conversat__Accou__00DF2177",
                        column: x => x.AccountId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK__Conversat__Conve__7FEAFD3E",
                        column: x => x.ConversationId,
                        principalSchema: "roamly",
                        principalTable: "Conversations",
                        principalColumn: "ConversationId");
                });

            migrationBuilder.CreateTable(
                name: "CustomPackageOffers",
                schema: "roamly",
                columns: table => new
                {
                    CustomOfferId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PackageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TravelerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PartySize = table.Column<short>(type: "smallint", nullable: false),
                    Origin = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    TotalMinor = table.Column<long>(type: "bigint", nullable: false),
                    ProposedTermsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CustomPa__54C00043EA8CD676", x => x.CustomOfferId);
                    table.UniqueConstraint("AK_CustomPackageOffers_CustomOfferId_PackageId_TravelerId", x => new { x.CustomOfferId, x.PackageId, x.TravelerId });
                    table.CheckConstraint("CK_CustomPackageOffers_1", "PartySize > 0");
                    table.CheckConstraint("CK_CustomPackageOffers_2", "Origin IN ('Local','Inbound')");
                    table.CheckConstraint("CK_CustomPackageOffers_3", "TotalMinor > 0");
                    table.CheckConstraint("CK_CustomPackageOffers_4", "ISJSON(ProposedTermsJson) = 1");
                    table.CheckConstraint("CK_CustomPackageOffers_5", "Status IN ('Offered','Accepted','Withdrawn','Expired')");
                    table.ForeignKey(
                        name: "FK__CustomPac__Curre__0D44F85C",
                        column: x => x.CurrencyCode,
                        principalSchema: "roamly",
                        principalTable: "Currencies",
                        principalColumn: "Code");
                    table.ForeignKey(
                        name: "FK__CustomPac__Packa__0A688BB1",
                        column: x => x.PackageId,
                        principalSchema: "roamly",
                        principalTable: "AgencyPackages",
                        principalColumn: "PackageId");
                    table.ForeignKey(
                        name: "FK__CustomPackageOff__1209AD79",
                        column: x => x.ConversationId,
                        principalSchema: "roamly",
                        principalTable: "Conversations",
                        principalColumn: "ConversationId");
                    table.ForeignKey(
                        name: "FK__CustomPackageOff__12FDD1B2",
                        columns: x => new { x.ConversationId, x.TravelerId },
                        principalSchema: "roamly",
                        principalTable: "ConversationParticipants",
                        principalColumns: new[] { "ConversationId", "AccountId" });
                });

            migrationBuilder.CreateTable(
                name: "Messages",
                schema: "roamly",
                columns: table => new
                {
                    MessageId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SenderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Body = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SentUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Messages__C87C0C9C8A737382", x => x.MessageId);
                    table.CheckConstraint("CK_Messages_1", "LEN(TRIM(Body)) > 0");
                    table.ForeignKey(
                        name: "FK__Messages__04AFB25B",
                        columns: x => new { x.ConversationId, x.SenderId },
                        principalSchema: "roamly",
                        principalTable: "ConversationParticipants",
                        principalColumns: new[] { "ConversationId", "AccountId" });
                });

            migrationBuilder.CreateTable(
                name: "Bookings",
                schema: "roamly",
                columns: table => new
                {
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    PaymentMode = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    PaymentExpiresUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    PayoutPaidUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    PayoutReference = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PackageId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CustomOfferId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PartnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TravelerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PartySize = table.Column<short>(type: "smallint", nullable: false),
                    Status = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: false, defaultValue: "PendingPayment"),
                    OfferTitle = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    TermsSnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    GrossMinor = table.Column<long>(type: "bigint", nullable: false),
                    CommissionBasisPoints = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)2000),
                    CommissionMinor = table.Column<long>(type: "bigint", nullable: true, computedColumnSql: "(CONVERT([bigint],round((CONVERT([decimal](24,0),[GrossMinor])*[CommissionBasisPoints])/(10000.0),(0))))", stored: true),
                    PartnerDueMinor = table.Column<long>(type: "bigint", nullable: true, computedColumnSql: "([GrossMinor]-CONVERT([bigint],round((CONVERT([decimal](24,0),[GrossMinor])*[CommissionBasisPoints])/(10000.0),(0))))", stored: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    ConfirmedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Bookings__73951AED1FD97593", x => x.BookingId);
                    table.CheckConstraint("CK_Bookings_1", "PaymentMode IN ('Full','Split')");
                    table.CheckConstraint("CK_Bookings_10", "PartnerId <> TravelerId");
                    table.CheckConstraint("CK_Bookings_2", "PartySize > 0");
                    table.CheckConstraint("CK_Bookings_3", "Status IN ('PendingPayment','Confirmed','Cancelled','Expired')");
                    table.CheckConstraint("CK_Bookings_4", "ISJSON(TermsSnapshotJson) = 1");
                    table.CheckConstraint("CK_Bookings_5", "GrossMinor > 0");
                    table.CheckConstraint("CK_Bookings_6", "CommissionBasisPoints BETWEEN 0 AND 10000");
                    table.CheckConstraint("CK_Bookings_7", "(ServiceId IS NOT NULL AND PackageId IS NULL AND CustomOfferId IS NULL) OR (ServiceId IS NULL AND PackageId IS NOT NULL)");
                    table.CheckConstraint("CK_Bookings_8", "Status <> 'Confirmed' OR ConfirmedUtc IS NOT NULL");
                    table.CheckConstraint("CK_Bookings_9", "(PayoutPaidUtc IS NULL AND PayoutReference IS NULL) OR (PayoutPaidUtc IS NOT NULL AND PayoutReference IS NOT NULL AND Status = 'Confirmed')");
                    table.ForeignKey(
                        name: "FK__Bookings__214BF109",
                        columns: x => new { x.ServiceId, x.PartnerId },
                        principalSchema: "roamly",
                        principalTable: "SupplierServices",
                        principalColumns: new[] { "ServiceId", "SupplierId" });
                    table.ForeignKey(
                        name: "FK__Bookings__22401542",
                        columns: x => new { x.PackageId, x.PartnerId },
                        principalSchema: "roamly",
                        principalTable: "AgencyPackages",
                        principalColumns: new[] { "PackageId", "AgencyId" });
                    table.ForeignKey(
                        name: "FK__Bookings__4589517F",
                        columns: x => new { x.CustomOfferId, x.PackageId, x.TravelerId },
                        principalSchema: "roamly",
                        principalTable: "CustomPackageOffers",
                        principalColumns: new[] { "CustomOfferId", "PackageId", "TravelerId" });
                    table.ForeignKey(
                        name: "FK__Bookings__Curren__1C873BEC",
                        column: x => x.CurrencyCode,
                        principalSchema: "roamly",
                        principalTable: "Currencies",
                        principalColumn: "Code");
                    table.ForeignKey(
                        name: "FK__Bookings__Travel__17C286CF",
                        column: x => x.TravelerId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                });

            migrationBuilder.CreateTable(
                name: "CommunityPosts",
                schema: "roamly",
                columns: table => new
                {
                    PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlaceId = table.Column<int>(type: "int", nullable: true),
                    PartnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Kind = table.Column<string>(type: "varchar(8)", unicode: false, maxLength: 8, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(3000)", maxLength: 3000, nullable: false),
                    Rating = table.Column<byte>(type: "tinyint", nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Communit__AA126018576AC4D1", x => x.PostId);
                    table.CheckConstraint("CK_CommunityPosts_1", "Kind IN ('Story','Tip','Review')");
                    table.CheckConstraint("CK_CommunityPosts_2", "Rating BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_CommunityPosts_3", "(Kind = 'Review' AND Rating IS NOT NULL AND BookingId IS NOT NULL) OR (Kind <> 'Review' AND Rating IS NULL)");
                    table.ForeignKey(
                        name: "FK__Community__Autho__318258D2",
                        column: x => x.AuthorId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK__Community__Booki__345EC57D",
                        column: x => x.BookingId,
                        principalSchema: "roamly",
                        principalTable: "Bookings",
                        principalColumn: "BookingId");
                    table.ForeignKey(
                        name: "FK__Community__Partn__336AA144",
                        column: x => x.PartnerId,
                        principalSchema: "roamly",
                        principalTable: "PartnerProfiles",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK__Community__Place__32767D0B",
                        column: x => x.PlaceId,
                        principalSchema: "roamly",
                        principalTable: "Places",
                        principalColumn: "PlaceId");
                });

            migrationBuilder.CreateTable(
                name: "PaymentShares",
                schema: "roamly",
                columns: table => new
                {
                    ShareId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AmountMinor = table.Column<long>(type: "bigint", nullable: false),
                    ProviderCode = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: true),
                    ProviderReference = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    PaidUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__PaymentS__D32A3FEE8F0F50BA", x => x.ShareId);
                    table.CheckConstraint("CK_PaymentShares_1", "AmountMinor > 0");
                    table.CheckConstraint("CK_PaymentShares_2", "(PaidUtc IS NULL AND ProviderCode IS NULL AND ProviderReference IS NULL) OR (PaidUtc IS NOT NULL AND ProviderCode IS NOT NULL AND ProviderReference IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK__PaymentSh__Booki__2AD55B43",
                        column: x => x.BookingId,
                        principalSchema: "roamly",
                        principalTable: "Bookings",
                        principalColumn: "BookingId");
                    table.ForeignKey(
                        name: "FK__PaymentSh__Payer__2BC97F7C",
                        column: x => x.PayerId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                });

            migrationBuilder.CreateTable(
                name: "CommunityComments",
                schema: "roamly",
                columns: table => new
                {
                    CommentId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Body = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Communit__C3B4DFCAAA2E70EA", x => x.CommentId);
                    table.ForeignKey(
                        name: "FK__Community__Autho__3BFFE745",
                        column: x => x.AuthorId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK__Community__PostI__3B0BC30C",
                        column: x => x.PostId,
                        principalSchema: "roamly",
                        principalTable: "CommunityPosts",
                        principalColumn: "PostId");
                });

            migrationBuilder.CreateTable(
                name: "CommunityLikes",
                schema: "roamly",
                columns: table => new
                {
                    PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Communit__D95BBA42D6C605CB", x => new { x.PostId, x.AccountId });
                    table.ForeignKey(
                        name: "FK__Community__Accou__40C49C62",
                        column: x => x.AccountId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK__Community__PostI__3FD07829",
                        column: x => x.PostId,
                        principalSchema: "roamly",
                        principalTable: "CommunityPosts",
                        principalColumn: "PostId");
                });

            migrationBuilder.CreateTable(
                name: "CommunityMedia",
                schema: "roamly",
                columns: table => new
                {
                    MediaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MediaKind = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Communit__B2C2B5CFF50AE4AD", x => x.MediaId);
                    table.CheckConstraint("CK_CommunityMedia_1", "MediaKind IN ('Image','Video')");
                    table.ForeignKey(
                        name: "FK__Community__PostI__43A1090D",
                        column: x => x.PostId,
                        principalSchema: "roamly",
                        principalTable: "CommunityPosts",
                        principalColumn: "PostId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_PreferredCurrency",
                schema: "roamly",
                table: "Accounts",
                column: "PreferredCurrency");

            migrationBuilder.CreateIndex(
                name: "UQ__Accounts__368B291A311C5084",
                schema: "roamly",
                table: "Accounts",
                column: "NormalizedEmail",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AgencyPackages_AgencyId",
                schema: "roamly",
                table: "AgencyPackages",
                column: "AgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_AgencyPackages_CurrencyCode",
                schema: "roamly",
                table: "AgencyPackages",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_AgencyPackages_PlaceId",
                schema: "roamly",
                table: "AgencyPackages",
                column: "PlaceId");

            migrationBuilder.CreateIndex(
                name: "UQ__AgencyPa__9B7C61A05A9E68BE",
                schema: "roamly",
                table: "AgencyPackages",
                columns: new[] { "PackageId", "AgencyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_CurrencyCode",
                schema: "roamly",
                table: "Bookings",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_CustomOfferId_PackageId_TravelerId",
                schema: "roamly",
                table: "Bookings",
                columns: new[] { "CustomOfferId", "PackageId", "TravelerId" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_Package",
                schema: "roamly",
                table: "Bookings",
                columns: new[] { "PackageId", "ServiceDate", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_PackageId_PartnerId",
                schema: "roamly",
                table: "Bookings",
                columns: new[] { "PackageId", "PartnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_Partner",
                schema: "roamly",
                table: "Bookings",
                columns: new[] { "PartnerId", "Status", "ServiceDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_Service",
                schema: "roamly",
                table: "Bookings",
                columns: new[] { "ServiceId", "ServiceDate", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_ServiceId_PartnerId",
                schema: "roamly",
                table: "Bookings",
                columns: new[] { "ServiceId", "PartnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_Traveler",
                schema: "roamly",
                table: "Bookings",
                columns: new[] { "TravelerId", "CreatedUtc" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "UX_Bookings_PayoutReference",
                schema: "roamly",
                table: "Bookings",
                column: "PayoutReference",
                unique: true,
                filter: "([PayoutReference] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "UQ__Categori__A25C5AA73B8A3236",
                schema: "roamly",
                table: "Categories",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommunityComments_AuthorId",
                schema: "roamly",
                table: "CommunityComments",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityComments_PostId",
                schema: "roamly",
                table: "CommunityComments",
                column: "PostId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityLikes_AccountId",
                schema: "roamly",
                table: "CommunityLikes",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityMedia_PostId",
                schema: "roamly",
                table: "CommunityMedia",
                column: "PostId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPosts_AuthorId",
                schema: "roamly",
                table: "CommunityPosts",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPosts_Created",
                schema: "roamly",
                table: "CommunityPosts",
                column: "CreatedUtc",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPosts_PartnerId",
                schema: "roamly",
                table: "CommunityPosts",
                column: "PartnerId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityPosts_PlaceId",
                schema: "roamly",
                table: "CommunityPosts",
                column: "PlaceId");

            migrationBuilder.CreateIndex(
                name: "UX_CommunityPosts_BookingReview",
                schema: "roamly",
                table: "CommunityPosts",
                column: "BookingId",
                unique: true,
                filter: "([Kind]='Review')");

            migrationBuilder.CreateIndex(
                name: "IX_ConversationParticipants_AccountId",
                schema: "roamly",
                table: "ConversationParticipants",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_PackageId",
                schema: "roamly",
                table: "Conversations",
                column: "PackageId");

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_RequestId",
                schema: "roamly",
                table: "Conversations",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_ServiceId",
                schema: "roamly",
                table: "Conversations",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "UQ__Conversa__1372DB2AECACF3E9",
                schema: "roamly",
                table: "Conversations",
                columns: new[] { "ConversationId", "PackageId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Coordination_Supplier",
                schema: "roamly",
                table: "CoordinationRequests",
                columns: new[] { "SupplierId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_CoordinationRequests_AgencyId",
                schema: "roamly",
                table: "CoordinationRequests",
                column: "AgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_CoordinationRequests_CurrencyCode",
                schema: "roamly",
                table: "CoordinationRequests",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_CoordinationRequests_PackageId_AgencyId",
                schema: "roamly",
                table: "CoordinationRequests",
                columns: new[] { "PackageId", "AgencyId" });

            migrationBuilder.CreateIndex(
                name: "IX_CoordinationRequests_PackageId_AttachedDayNumber",
                schema: "roamly",
                table: "CoordinationRequests",
                columns: new[] { "PackageId", "AttachedDayNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_CoordinationRequests_PlaceId",
                schema: "roamly",
                table: "CoordinationRequests",
                column: "PlaceId");

            migrationBuilder.CreateIndex(
                name: "IX_CoordinationRequests_ServiceId_SupplierId",
                schema: "roamly",
                table: "CoordinationRequests",
                columns: new[] { "ServiceId", "SupplierId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomPackageOffers_ConversationId_TravelerId",
                schema: "roamly",
                table: "CustomPackageOffers",
                columns: new[] { "ConversationId", "TravelerId" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomPackageOffers_CurrencyCode",
                schema: "roamly",
                table: "CustomPackageOffers",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_CustomPackageOffers_PackageId",
                schema: "roamly",
                table: "CustomPackageOffers",
                column: "PackageId");

            migrationBuilder.CreateIndex(
                name: "UQ__CustomPa__5E84FE22DF3BD71B",
                schema: "roamly",
                table: "CustomPackageOffers",
                columns: new[] { "CustomOfferId", "PackageId", "TravelerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeBranches_BranchId",
                schema: "roamly",
                table: "EmployeeBranches",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_SupplierId",
                schema: "roamly",
                table: "Employees",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "UQ__Employee__2E6E297B1D2B8CB7",
                schema: "roamly",
                table: "Employees",
                columns: new[] { "EmployeeId", "SupplierId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Friendships_AddresseeId",
                schema: "roamly",
                table: "Friendships",
                column: "AddresseeId");

            migrationBuilder.CreateIndex(
                name: "UQ__Friendsh__D73AA88DBFE6FDFF",
                schema: "roamly",
                table: "Friendships",
                columns: new[] { "PairLow", "PairHigh" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ConversationId_SenderId",
                schema: "roamly",
                table: "Messages",
                columns: new[] { "ConversationId", "SenderId" });

            migrationBuilder.CreateIndex(
                name: "IX_Messages_Thread",
                schema: "roamly",
                table: "Messages",
                columns: new[] { "ConversationId", "SentUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_OfferMedia_Package",
                schema: "roamly",
                table: "OfferMedia",
                columns: new[] { "PackageId", "SortOrder" },
                unique: true,
                filter: "([PackageId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "UX_OfferMedia_Service",
                schema: "roamly",
                table: "OfferMedia",
                columns: new[] { "ServiceId", "SortOrder" },
                unique: true,
                filter: "([ServiceId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_PackageCategories_CategoryId",
                schema: "roamly",
                table: "PackageCategories",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_PackageStops_PlaceId",
                schema: "roamly",
                table: "PackageStops",
                column: "PlaceId");

            migrationBuilder.CreateIndex(
                name: "IX_PartnerProfiles_ReviewedBy",
                schema: "roamly",
                table: "PartnerProfiles",
                column: "ReviewedBy");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentShares_PayerId",
                schema: "roamly",
                table: "PaymentShares",
                column: "PayerId");

            migrationBuilder.CreateIndex(
                name: "UQ__PaymentS__1338A46AB95DEFD3",
                schema: "roamly",
                table: "PaymentShares",
                columns: new[] { "BookingId", "PayerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Shares_ProviderReference",
                schema: "roamly",
                table: "PaymentShares",
                columns: new[] { "ProviderCode", "ProviderReference" },
                unique: true,
                filter: "([ProviderReference] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "UQ__Places__BC7B5FB67D800B35",
                schema: "roamly",
                table: "Places",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlanPurchases_Account",
                schema: "roamly",
                table: "PlanPurchases",
                columns: new[] { "AccountId", "Status", "ChargeKind" });

            migrationBuilder.CreateIndex(
                name: "IX_PlanPurchases_CurrencyCode",
                schema: "roamly",
                table: "PlanPurchases",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_PlanPurchases_PlanCode",
                schema: "roamly",
                table: "PlanPurchases",
                column: "PlanCode");

            migrationBuilder.CreateIndex(
                name: "UX_PlanPurchases_PaidRegistration",
                schema: "roamly",
                table: "PlanPurchases",
                column: "AccountId",
                unique: true,
                filter: "([ChargeKind]='Registration' AND [Status]='Paid')");

            migrationBuilder.CreateIndex(
                name: "UX_PlanPurchases_PaymentRef",
                schema: "roamly",
                table: "PlanPurchases",
                column: "PaymentReference",
                unique: true,
                filter: "([PaymentReference] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_Plans_CurrencyCode",
                schema: "roamly",
                table: "Plans",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceBranches_CategoryId",
                schema: "roamly",
                table: "ServiceBranches",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "UQ__ServiceB__A25C5AA78B8899AA",
                schema: "roamly",
                table: "ServiceBranches",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceEmployees_EmployeeId_BranchId",
                schema: "roamly",
                table: "ServiceEmployees",
                columns: new[] { "EmployeeId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceEmployees_EmployeeId_SupplierId",
                schema: "roamly",
                table: "ServiceEmployees",
                columns: new[] { "EmployeeId", "SupplierId" });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceEmployees_ServiceId_BranchId_SupplierId",
                schema: "roamly",
                table: "ServiceEmployees",
                columns: new[] { "ServiceId", "BranchId", "SupplierId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierServices_BranchId",
                schema: "roamly",
                table: "SupplierServices",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierServices_CurrencyCode",
                schema: "roamly",
                table: "SupplierServices",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierServices_PlaceId",
                schema: "roamly",
                table: "SupplierServices",
                column: "PlaceId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierServices_SupplierId",
                schema: "roamly",
                table: "SupplierServices",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "UQ__Supplier__3A46D491EEDDD5C1",
                schema: "roamly",
                table: "SupplierServices",
                columns: new[] { "ServiceId", "BranchId", "SupplierId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ__Supplier__91A5D660218A184B",
                schema: "roamly",
                table: "SupplierServices",
                columns: new[] { "ServiceId", "SupplierId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TripInterests_CategoryId",
                schema: "roamly",
                table: "TripInterests",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_TripPlans_CurrencyCode",
                schema: "roamly",
                table: "TripPlans",
                column: "CurrencyCode");

            migrationBuilder.CreateIndex(
                name: "IX_TripPlans_TravelerId",
                schema: "roamly",
                table: "TripPlans",
                column: "TravelerId");

            migrationBuilder.CreateIndex(
                name: "IX_TripPlanShares_TravelerId",
                schema: "roamly",
                table: "TripPlanShares",
                column: "TravelerId");

            migrationBuilder.CreateIndex(
                name: "IX_TripPlanStops_PlaceId",
                schema: "roamly",
                table: "TripPlanStops",
                column: "PlaceId");
            // SQL Server allows this foreign key to target a nullable unique key.
            migrationBuilder.AddForeignKey(
                name: "FK_CustomPackageOffers_Conversations_Package",
                schema: "roamly",
                table: "CustomPackageOffers",
                columns: new[] { "ConversationId", "PackageId" },
                principalSchema: "roamly",
                principalTable: "Conversations",
                principalColumns: new[] { "ConversationId", "PackageId" });

            migrationBuilder.Sql(ReadSql("ReferenceData.sql"));
            var procedure = ReadSql("RecordCapturedShare.sql").Replace("'", "''");
            migrationBuilder.Sql($"EXEC(N'{procedure}');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS roamly.RecordCapturedShare;");
            migrationBuilder.DropForeignKey("FK_CustomPackageOffers_Conversations_Package", "CustomPackageOffers", "roamly");

            migrationBuilder.DropTable(
                name: "CommunityComments",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "CommunityLikes",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "CommunityMedia",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "Friendships",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "Messages",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "OfferMedia",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "PackageCategories",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "PackageStops",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "PaymentShares",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "PlanPurchases",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "ServiceEmployees",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "TripInterests",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "TripPlanDays",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "TripPlanShares",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "TripPlanStops",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "CommunityPosts",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "Plans",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "EmployeeBranches",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "TripPlans",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "Bookings",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "Employees",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "CustomPackageOffers",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "ConversationParticipants",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "Conversations",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "CoordinationRequests",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "PackageDays",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "SupplierServices",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "AgencyPackages",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "ServiceBranches",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "PartnerProfiles",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "Places",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "Categories",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "Accounts",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "Currencies",
                schema: "roamly");
        }

        private static string ReadSql(string name)
        {
            using var stream = typeof(InitialRoamly).Assembly.GetManifestResourceStream($"Roamly.Web.Data.Sql.{name}")
                ?? throw new InvalidOperationException($"Missing migration SQL resource: {name}");
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
