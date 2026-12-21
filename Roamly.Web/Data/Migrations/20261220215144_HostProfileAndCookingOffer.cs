using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class HostProfileAndCookingOffer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AvailabilityNotes",
                schema: "roamly",
                table: "SupplierServices",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AcceptingRequests",
                schema: "roamly",
                table: "LocalHostProfiles",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "PrivateMeetingDetails",
                schema: "roamly",
                table: "HostingRequests",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
            migrationBuilder.Sql(DecisionTrigger(withCookingLink: true));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(DecisionTrigger(withCookingLink: false));
            migrationBuilder.DropColumn(
                name: "AvailabilityNotes",
                schema: "roamly",
                table: "SupplierServices");

            migrationBuilder.DropColumn(
                name: "AcceptingRequests",
                schema: "roamly",
                table: "LocalHostProfiles");

            migrationBuilder.DropColumn(
                name: "PrivateMeetingDetails",
                schema: "roamly",
                table: "HostingRequests");
        }

        private static string DecisionTrigger(bool withCookingLink)
        {
            var lockedColumns = withCookingLink ? ", d.PrivateMeetingDetails" : ", d.ServiceId";
            var incomingColumns = withCookingLink ? ", i.PrivateMeetingDetails" : ", i.ServiceId";
            var serviceRule = withCookingLink ? """
                OR (i.ServiceId IS DISTINCT FROM d.ServiceId AND NOT (
                    d.Status = 'Accepted' AND d.ServiceId IS NULL AND i.ServiceId IS NOT NULL
                    AND EXISTS (SELECT 1 FROM roamly.SupplierServices service
                        JOIN roamly.ServiceBranches branch ON branch.BranchId = service.BranchId
                        WHERE service.ServiceId = i.ServiceId AND service.SupplierId = i.SupplierId
                        AND branch.Code = 'cooking' AND service.Status = 'Draft' AND service.Capacity = i.PartySize)
                ))
                """ : "";

            return $"""
                CREATE OR ALTER TRIGGER roamly.TR_HostingRequests_Decision
                ON roamly.HostingRequests AFTER INSERT, UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (
                        SELECT 1 FROM deleted d LEFT JOIN inserted i ON i.Id = d.Id
                        WHERE d.Status <> 'Pending' AND (i.Id IS NULL OR EXISTS (
                            SELECT d.SupplierId, d.HostId, d.StartsUtc, d.PartySize, d.Dish, d.DietaryNotes,
                                   d.FeeMinor, d.CurrencyCode, d.Status, d.DecisionUtc, d.DecisionReason{lockedColumns}
                            EXCEPT
                            SELECT i.SupplierId, i.HostId, i.StartsUtc, i.PartySize, i.Dish, i.DietaryNotes,
                                   i.FeeMinor, i.CurrencyCode, i.Status, i.DecisionUtc, i.DecisionReason{incomingColumns}
                        ) {serviceRule})
                    )
                    THROW 51040, 'A decided hosting request is immutable.', 1;

                    IF EXISTS (SELECT 1 FROM inserted i JOIN roamly.Accounts s ON s.AccountId = i.SupplierId
                        JOIN roamly.Accounts h ON h.AccountId = i.HostId
                        WHERE s.RoleCode <> 'Supplier' OR h.RoleCode <> 'Host'
                        OR NOT EXISTS (SELECT 1 FROM roamly.AccountReviews r WHERE r.AccountId = i.HostId AND r.Status = 'Approved'))
                    THROW 51041, 'A hosting request requires a supplier and an approved host.', 1;
                END;
                """;
        }
    }
}
