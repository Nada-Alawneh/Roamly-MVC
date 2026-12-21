using Microsoft.EntityFrameworkCore.Migrations;

namespace Roamly.Web.Data.Migrations;

public partial class UnifiedInboxEvents : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TRIGGER roamly.TR_Messages_Inbox ON roamly.Messages AFTER INSERT
            AS
            BEGIN
                SET NOCOUNT ON;
                INSERT roamly.Notifications (Id, AccountId, EventKey, Channel, PayloadJson, Status, CreatedUtc)
                SELECT NEWID(), participant.AccountId, CONCAT('message:', message.MessageId), 'InApp',
                    (SELECT 'New message' AS title,
                        CONCAT('/inbox/', LOWER(CONVERT(char(36), message.ConversationId))) AS link FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                    'Pending', message.SentUtc
                FROM inserted message
                JOIN roamly.ConversationParticipants participant ON participant.ConversationId = message.ConversationId
                JOIN roamly.Conversations conversation ON conversation.ConversationId = message.ConversationId
                JOIN roamly.Accounts account ON account.AccountId = participant.AccountId
                WHERE participant.AccountId <> message.SenderId AND participant.HiddenUtc IS NULL
                    AND account.IsSuspended = 0 AND conversation.ConversationKind <> 'Friends';
            END
            """);

        AddStatusTrigger(migrationBuilder, "HostingRequests", "Id", "hosting", "Hosting request updated",
            "", "SELECT CASE WHEN previous.Id IS NULL THEN item.HostId ELSE item.SupplierId END AS AccountId",
            "CONCAT('/hosting/', item.Id)");
        AddStatusTrigger(migrationBuilder, "CoordinationRequests", "RequestId", "activity", "Supplier activity request updated",
            "", """
            SELECT item.SupplierId AS AccountId WHERE previous.RequestId IS NULL OR item.Status IN ('Confirmed','Cancelled')
            UNION SELECT item.AgencyId WHERE previous.RequestId IS NOT NULL AND item.Status NOT IN ('Confirmed','Cancelled')
            """, "CONCAT('/agencyDashboard/package-studio/activity/', item.RequestId)");
        AddStatusTrigger(migrationBuilder, "CustomPackageOffers", "CustomOfferId", "offer", "Private offer updated",
            "JOIN roamly.AgencyPackages package ON package.PackageId = item.PackageId",
            "SELECT CASE WHEN item.Status = 'Accepted' THEN package.AgencyId ELSE item.TravelerId END AS AccountId",
            "CONCAT('/package-changes/', item.ConversationId)");
        AddStatusTrigger(migrationBuilder, "BookingRevisions", "Id", "replacement", "Booking alternative updated",
            "JOIN roamly.Bookings booking ON booking.BookingId = item.BookingId",
            "SELECT CASE WHEN previous.Id IS NULL THEN booking.TravelerId ELSE booking.PartnerId END AS AccountId",
            "CONCAT('/booking-alternatives/', item.BookingId)");
        AddStatusTrigger(migrationBuilder, "Bookings", "BookingId", "booking", "Booking updated",
            "", "SELECT item.TravelerId AS AccountId UNION SELECT item.PartnerId",
            "CONCAT('/booking-alternatives/', item.BookingId)");
        AddStatusTrigger(migrationBuilder, "BookingPayouts", "Id", "payout", "Payout updated",
            "", "SELECT item.BeneficiaryId AS AccountId", "'/inbox/notifications'");
    }

    private static void AddStatusTrigger(MigrationBuilder migrationBuilder, string table, string key, string topic,
        string title, string relatedRecord, string recipients, string link)
    {
        migrationBuilder.Sql($"""
            CREATE TRIGGER roamly.TR_{table}_Inbox ON roamly.{table} AFTER INSERT, UPDATE
            AS
            BEGIN
                SET NOCOUNT ON;
                INSERT roamly.Notifications (Id, AccountId, EventKey, Channel, PayloadJson, Status, CreatedUtc)
                SELECT NEWID(), recipient.AccountId, notice.EventKey, 'InApp',
                    (SELECT '{title}' AS title, {link} AS link FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                    'Pending', SYSUTCDATETIME()
                FROM inserted item
                LEFT JOIN deleted previous ON previous.{key} = item.{key}
                {relatedRecord}
                CROSS APPLY ({recipients}) recipient
                CROSS APPLY (SELECT CONCAT('{topic}:', item.{key}, ':', item.Status) AS EventKey) notice
                JOIN roamly.Accounts account ON account.AccountId = recipient.AccountId
                WHERE (previous.{key} IS NULL OR previous.Status <> item.Status)
                    AND account.IsSuspended = 0
                    AND NOT EXISTS (SELECT 1 FROM roamly.Notifications existing WHERE existing.AccountId = recipient.AccountId
                        AND existing.EventKey = notice.EventKey AND existing.Channel = 'InApp');
            END
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var table in new[] { "Messages", "HostingRequests", "CoordinationRequests", "CustomPackageOffers",
                     "BookingRevisions", "Bookings", "BookingPayouts" })
            migrationBuilder.Sql($"DROP TRIGGER IF EXISTS roamly.TR_{table}_Inbox;");
    }
}
