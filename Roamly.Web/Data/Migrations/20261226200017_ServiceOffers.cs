using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class ServiceOffers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ServiceOffers",
                schema: "roamly",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "(newsequentialid())"),
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TravelerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PartySize = table.Column<short>(type: "smallint", nullable: false),
                    ServiceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TotalMinor = table.Column<long>(type: "bigint", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Withdrawn = table.Column<bool>(type: "bit", nullable: false),
                    ExpiresUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceOffers", x => x.Id);
                    table.CheckConstraint("CK_ServiceOffers_1", "PartySize > 0");
                    table.CheckConstraint("CK_ServiceOffers_2", "TotalMinor > 0");
                    table.ForeignKey(
                        name: "FK_ServiceOffers_Accounts_TravelerId",
                        column: x => x.TravelerId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId");
                    table.ForeignKey(
                        name: "FK_ServiceOffers_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalSchema: "roamly",
                        principalTable: "Bookings",
                        principalColumn: "BookingId");
                    table.ForeignKey(
                        name: "FK_ServiceOffers_Conversations_ConversationId",
                        column: x => x.ConversationId,
                        principalSchema: "roamly",
                        principalTable: "Conversations",
                        principalColumn: "ConversationId");
                    table.ForeignKey(
                        name: "FK_ServiceOffers_SupplierServices_ServiceId",
                        column: x => x.ServiceId,
                        principalSchema: "roamly",
                        principalTable: "SupplierServices",
                        principalColumn: "ServiceId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceOffers_BookingId",
                schema: "roamly",
                table: "ServiceOffers",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceOffers_ConversationId",
                schema: "roamly",
                table: "ServiceOffers",
                column: "ConversationId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceOffers_ServiceId",
                schema: "roamly",
                table: "ServiceOffers",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceOffers_TravelerId",
                schema: "roamly",
                table: "ServiceOffers",
                column: "TravelerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ServiceOffers",
                schema: "roamly");
        }
    }
}
