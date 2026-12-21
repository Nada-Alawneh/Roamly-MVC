using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgencyItineraryDays : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DestinationId",
                schema: "roamly",
                table: "PackageDays",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HotelName",
                schema: "roamly",
                table: "PackageDays",
                type: "nvarchar(180)",
                maxLength: 180,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HotelReference",
                schema: "roamly",
                table: "PackageDays",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Meals",
                schema: "roamly",
                table: "PackageDays",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "Rooms",
                schema: "roamly",
                table: "PackageDays",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TransportDetails",
                schema: "roamly",
                table: "PackageDays",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PackageDays_DestinationId",
                schema: "roamly",
                table: "PackageDays",
                column: "DestinationId");

            migrationBuilder.AddForeignKey(
                name: "FK_PackageDays_Places_DestinationId",
                schema: "roamly",
                table: "PackageDays",
                column: "DestinationId",
                principalSchema: "roamly",
                principalTable: "Places",
                principalColumn: "PlaceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PackageDays_Places_DestinationId",
                schema: "roamly",
                table: "PackageDays");

            migrationBuilder.DropIndex(
                name: "IX_PackageDays_DestinationId",
                schema: "roamly",
                table: "PackageDays");

            migrationBuilder.DropColumn(
                name: "DestinationId",
                schema: "roamly",
                table: "PackageDays");

            migrationBuilder.DropColumn(
                name: "HotelName",
                schema: "roamly",
                table: "PackageDays");

            migrationBuilder.DropColumn(
                name: "HotelReference",
                schema: "roamly",
                table: "PackageDays");

            migrationBuilder.DropColumn(
                name: "Meals",
                schema: "roamly",
                table: "PackageDays");

            migrationBuilder.DropColumn(
                name: "Rooms",
                schema: "roamly",
                table: "PackageDays");

            migrationBuilder.DropColumn(
                name: "TransportDetails",
                schema: "roamly",
                table: "PackageDays");
        }
    }
}
