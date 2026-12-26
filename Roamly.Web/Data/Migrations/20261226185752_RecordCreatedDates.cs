using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class RecordCreatedDates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedUtc",
                schema: "roamly",
                table: "SupplierServices",
                type: "datetime2(3)",
                precision: 3,
                nullable: true,
                defaultValueSql: "(sysutcdatetime())");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedUtc",
                schema: "roamly",
                table: "HostingRequests",
                type: "datetime2(3)",
                precision: 3,
                nullable: true,
                defaultValueSql: "(sysutcdatetime())");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedUtc",
                schema: "roamly",
                table: "CoordinationRequests",
                type: "datetime2(3)",
                precision: 3,
                nullable: true,
                defaultValueSql: "(sysutcdatetime())");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedUtc",
                schema: "roamly",
                table: "AgencyPackages",
                type: "datetime2(3)",
                precision: 3,
                nullable: true,
                defaultValueSql: "(sysutcdatetime())");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedUtc",
                schema: "roamly",
                table: "SupplierServices");

            migrationBuilder.DropColumn(
                name: "CreatedUtc",
                schema: "roamly",
                table: "HostingRequests");

            migrationBuilder.DropColumn(
                name: "CreatedUtc",
                schema: "roamly",
                table: "CoordinationRequests");

            migrationBuilder.DropColumn(
                name: "CreatedUtc",
                schema: "roamly",
                table: "AgencyPackages");
        }
    }
}
