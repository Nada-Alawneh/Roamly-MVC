using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class DeferredPaymentWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Bookings_1",
                schema: "roamly",
                table: "Bookings");

            migrationBuilder.AddColumn<Guid>(
                name: "ManualAccessGrantedById",
                schema: "roamly",
                table: "PartnerProfiles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ManualAccessUntilUtc",
                schema: "roamly",
                table: "PartnerProfiles",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Bookings_1",
                schema: "roamly",
                table: "Bookings",
                sql: "PaymentMode IN ('Full','Split','None')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Bookings_1",
                schema: "roamly",
                table: "Bookings");

            migrationBuilder.Sql("UPDATE roamly.Bookings SET PaymentMode = 'Full' WHERE PaymentMode = 'None';");

            migrationBuilder.DropColumn(
                name: "ManualAccessGrantedById",
                schema: "roamly",
                table: "PartnerProfiles");

            migrationBuilder.DropColumn(
                name: "ManualAccessUntilUtc",
                schema: "roamly",
                table: "PartnerProfiles");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Bookings_1",
                schema: "roamly",
                table: "Bookings",
                sql: "PaymentMode IN ('Full','Split')");
        }
    }
}
