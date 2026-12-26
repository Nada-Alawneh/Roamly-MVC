using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class SupplierInquiries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SupplierInquiries",
                schema: "roamly",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    AgencyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PlaceId = table.Column<int>(type: "int", nullable: false),
                    Activity = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    ActivityArabic = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    Details = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: true),
                    LocalTime = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    GroupSize = table.Column<short>(type: "smallint", nullable: false),
                    PerPerson = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    QuotedMinor = table.Column<long>(type: "bigint", nullable: true),
                    QuoteExpiresUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    Answer = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierInquiries", x => x.Id);
                    table.CheckConstraint("CK_SupplierInquiries_1", "GroupSize > 0");
                    table.CheckConstraint("CK_SupplierInquiries_2", "Status IN ('Pending','Quoted','Declined','Cancelled','Added')");
                    table.ForeignKey(
                        name: "FK_SupplierInquiries_Accounts_AgencyId",
                        column: x => x.AgencyId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK_SupplierInquiries_Accounts_SupplierId",
                        column: x => x.SupplierId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK_SupplierInquiries_CoordinationRequests_RequestId",
                        column: x => x.RequestId,
                        principalSchema: "roamly",
                        principalTable: "CoordinationRequests",
                        principalColumn: "RequestId");
                    table.ForeignKey(
                        name: "FK_SupplierInquiries_Places_PlaceId",
                        column: x => x.PlaceId,
                        principalSchema: "roamly",
                        principalTable: "Places",
                        principalColumn: "PlaceId");
                    table.ForeignKey(
                        name: "FK_SupplierInquiries_SupplierServices_ServiceId",
                        column: x => x.ServiceId,
                        principalSchema: "roamly",
                        principalTable: "SupplierServices",
                        principalColumn: "ServiceId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInquiries_AgencyId",
                schema: "roamly",
                table: "SupplierInquiries",
                column: "AgencyId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInquiries_PlaceId",
                schema: "roamly",
                table: "SupplierInquiries",
                column: "PlaceId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInquiries_RequestId",
                schema: "roamly",
                table: "SupplierInquiries",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInquiries_ServiceId",
                schema: "roamly",
                table: "SupplierInquiries",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInquiries_SupplierId_Status",
                schema: "roamly",
                table: "SupplierInquiries",
                columns: new[] { "SupplierId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SupplierInquiries",
                schema: "roamly");
        }
    }
}
