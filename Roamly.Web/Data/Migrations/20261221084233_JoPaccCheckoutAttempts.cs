using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class JoPaccCheckoutAttempts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "JoPaccCheckoutAttempts",
                schema: "roamly",
                columns: table => new
                {
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MessageId = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    GatewayStatus = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JoPaccCheckoutAttempts", x => x.BookingId);
                    table.ForeignKey(
                        name: "FK_JoPaccCheckoutAttempts_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalSchema: "roamly",
                        principalTable: "Bookings",
                        principalColumn: "BookingId",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "JoPaccCheckoutAttempts",
                schema: "roamly");
        }
    }
}
