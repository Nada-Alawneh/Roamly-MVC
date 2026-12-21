using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AccountEmailQueue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "NextAttemptUtc",
                schema: "roamly",
                table: "Notifications",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_NextAttemptUtc",
                schema: "roamly",
                table: "Notifications",
                column: "NextAttemptUtc",
                filter: "[NextAttemptUtc] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notifications_NextAttemptUtc",
                schema: "roamly",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "NextAttemptUtc",
                schema: "roamly",
                table: "Notifications");
        }
    }
}
