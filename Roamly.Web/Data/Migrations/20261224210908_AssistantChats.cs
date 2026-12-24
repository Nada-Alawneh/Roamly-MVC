using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AssistantChats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AssistantChats",
                schema: "roamly",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    UpdatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssistantChats", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssistantChats_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "roamly",
                        principalTable: "Accounts",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssistantMessages",
                schema: "roamly",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChatId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromUser = table.Column<bool>(type: "bit", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    HotelArea = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssistantMessages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssistantMessages_AssistantChats_ChatId",
                        column: x => x.ChatId,
                        principalSchema: "roamly",
                        principalTable: "AssistantChats",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssistantChats_AccountId_UpdatedUtc",
                schema: "roamly",
                table: "AssistantChats",
                columns: new[] { "AccountId", "UpdatedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AssistantMessages_ChatId",
                schema: "roamly",
                table: "AssistantMessages",
                column: "ChatId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssistantMessages",
                schema: "roamly");

            migrationBuilder.DropTable(
                name: "AssistantChats",
                schema: "roamly");
        }
    }
}
