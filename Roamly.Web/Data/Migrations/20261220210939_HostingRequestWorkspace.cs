using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class HostingRequestWorkspace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HostingRequests_LocalHostProfiles_HostId",
                schema: "roamly",
                table: "HostingRequests");

            migrationBuilder.AddForeignKey(
                name: "FK_HostingRequests_Accounts_HostId",
                schema: "roamly",
                table: "HostingRequests",
                column: "HostId",
                principalSchema: "roamly",
                principalTable: "Accounts",
                principalColumn: "AccountId");

            migrationBuilder.Sql("""
                INSERT INTO roamly.Conversations (ConversationKind, HostingRequestId)
                SELECT 'HostRequest', request.Id
                FROM roamly.HostingRequests request
                WHERE NOT EXISTS (SELECT 1 FROM roamly.Conversations thread WHERE thread.HostingRequestId = request.Id);

                INSERT INTO roamly.ConversationParticipants (ConversationId, AccountId)
                SELECT thread.ConversationId, party.AccountId
                FROM roamly.Conversations thread
                JOIN roamly.HostingRequests request ON request.Id = thread.HostingRequestId
                CROSS APPLY (VALUES (request.SupplierId), (request.HostId)) party(AccountId)
                WHERE NOT EXISTS (
                    SELECT 1 FROM roamly.ConversationParticipants member
                    WHERE member.ConversationId = thread.ConversationId AND member.AccountId = party.AccountId);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HostingRequests_Accounts_HostId",
                schema: "roamly",
                table: "HostingRequests");

            migrationBuilder.AddForeignKey(
                name: "FK_HostingRequests_LocalHostProfiles_HostId",
                schema: "roamly",
                table: "HostingRequests",
                column: "HostId",
                principalSchema: "roamly",
                principalTable: "LocalHostProfiles",
                principalColumn: "Id");
        }
    }
}
