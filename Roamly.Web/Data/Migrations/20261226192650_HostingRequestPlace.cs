using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class HostingRequestPlace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PlaceId",
                schema: "roamly",
                table: "HostingRequests",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_HostingRequests_PlaceId",
                schema: "roamly",
                table: "HostingRequests",
                column: "PlaceId");

            migrationBuilder.AddForeignKey(
                name: "FK_HostingRequests_Places_PlaceId",
                schema: "roamly",
                table: "HostingRequests",
                column: "PlaceId",
                principalSchema: "roamly",
                principalTable: "Places",
                principalColumn: "PlaceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HostingRequests_Places_PlaceId",
                schema: "roamly",
                table: "HostingRequests");

            migrationBuilder.DropIndex(
                name: "IX_HostingRequests_PlaceId",
                schema: "roamly",
                table: "HostingRequests");

            migrationBuilder.DropColumn(
                name: "PlaceId",
                schema: "roamly",
                table: "HostingRequests");
        }
    }
}
