using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class BookingRefunds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_BookingPayouts_Settlement",
                schema: "roamly",
                table: "BookingPayouts");

            migrationBuilder.CreateTable(
                name: "BookingRefunds",
                schema: "roamly",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ReviewNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AmountMinor = table.Column<long>(type: "bigint", nullable: false),
                    RequestedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewedUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingRefunds", x => x.Id);
                    table.CheckConstraint("CK_BookingRefunds_Amount", "AmountMinor > 0");
                    table.CheckConstraint("CK_BookingRefunds_Decision", "(Status = 'Requested' AND ReviewedUtc IS NULL AND ReviewedById IS NULL AND Reference IS NULL) OR (Status = 'Declined' AND ReviewedUtc IS NOT NULL AND ReviewedById IS NOT NULL AND Reference IS NULL) OR (Status = 'Refunded' AND ReviewedUtc IS NOT NULL AND ReviewedById IS NOT NULL AND Reference IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_BookingRefunds_Accounts_RequestedById",
                        column: x => x.RequestedById,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK_BookingRefunds_Accounts_ReviewedById",
                        column: x => x.ReviewedById,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK_BookingRefunds_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalSchema: "roamly",
                        principalTable: "Bookings",
                        principalColumn: "BookingId");
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_BookingPayouts_Settlement",
                schema: "roamly",
                table: "BookingPayouts",
                sql: "AmountMinor > 0 AND Status IN ('Pending','Processing','Settled','Failed','Reversed','Cancelled') AND (Status NOT IN ('Settled','Reversed') OR (SettledUtc IS NOT NULL AND ProviderReference IS NOT NULL))");

            migrationBuilder.CreateIndex(
                name: "IX_BookingRefunds_BookingId",
                schema: "roamly",
                table: "BookingRefunds",
                column: "BookingId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookingRefunds_Reference",
                schema: "roamly",
                table: "BookingRefunds",
                column: "Reference",
                unique: true,
                filter: "[Reference] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BookingRefunds_RequestedById",
                schema: "roamly",
                table: "BookingRefunds",
                column: "RequestedById");

            migrationBuilder.CreateIndex(
                name: "IX_BookingRefunds_ReviewedById",
                schema: "roamly",
                table: "BookingRefunds",
                column: "ReviewedById");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BookingRefunds",
                schema: "roamly");

            migrationBuilder.DropCheckConstraint(
                name: "CK_BookingPayouts_Settlement",
                schema: "roamly",
                table: "BookingPayouts");

            migrationBuilder.AddCheckConstraint(
                name: "CK_BookingPayouts_Settlement",
                schema: "roamly",
                table: "BookingPayouts",
                sql: "AmountMinor > 0 AND Status IN ('Pending','Processing','Settled','Failed','Reversed') AND (Status NOT IN ('Settled','Reversed') OR (SettledUtc IS NOT NULL AND ProviderReference IS NOT NULL))");
        }
    }
}
