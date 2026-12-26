using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveServiceTeam : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ServiceEmployees",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "EmployeeBranches",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "Employees",
                schema: "roamly");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_SupplierServices_ServiceId_BranchId_SupplierId",
                schema: "roamly",
                table: "SupplierServices");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_SupplierServices_ServiceId_BranchId_SupplierId",
                schema: "roamly",
                table: "SupplierServices",
                columns: new[] { "ServiceId", "BranchId", "SupplierId" });

            migrationBuilder.CreateTable(
                name: "Employees",
                schema: "roamly",
                columns: table => new
                {
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    LanguageCodes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    QualificationStorageKey = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    WorkEmail = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    WorkPhone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true)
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
        }
    }
}
