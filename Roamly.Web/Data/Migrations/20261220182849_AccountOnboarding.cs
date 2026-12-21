using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AccountOnboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "MustChangePassword",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ApplicationDetails",
                schema: "roamly",
                table: "AccountReviews",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MustChangePassword",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ApplicationDetails",
                schema: "roamly",
                table: "AccountReviews");
        }
    }
}
