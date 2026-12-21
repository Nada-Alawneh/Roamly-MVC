using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgreementSignatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AgreementSignatures",
                schema: "roamly",
                columns: table => new
                {
                    AgreementKind = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    AgreementId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SignerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SignerName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Terms = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    InkJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SignedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgreementSignatures", x => new { x.AgreementKind, x.AgreementId, x.SignerId });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AgreementSignatures",
                schema: "roamly");
        }
    }
}
