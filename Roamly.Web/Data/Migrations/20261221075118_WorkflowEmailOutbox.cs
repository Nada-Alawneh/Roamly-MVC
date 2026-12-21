using Microsoft.EntityFrameworkCore.Migrations;

namespace Roamly.Web.Data.Migrations;

public partial class WorkflowEmailOutbox : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TRIGGER roamly.TR_Notifications_WorkflowEmail ON roamly.Notifications AFTER INSERT
            AS
            BEGIN
                SET NOCOUNT ON;
                IF NOT EXISTS (SELECT 1 FROM inserted WHERE Channel = 'InApp') RETURN;

                INSERT roamly.Notifications (Id, AccountId, EventKey, Channel, PayloadJson, Status, CreatedUtc, NextAttemptUtc)
                SELECT NEWID(), event.AccountId, event.EventKey, 'Email', N'{}', 'Pending', event.CreatedUtc, SYSUTCDATETIME()
                FROM inserted event
                WHERE event.Channel = 'InApp'
                    AND (event.EventKey LIKE 'hosting:%' OR event.EventKey LIKE 'activity:%'
                      OR event.EventKey LIKE 'booking:%' OR event.EventKey LIKE 'replacement:%'
                      OR event.EventKey LIKE 'payout:%' OR event.EventKey LIKE 'offer:%')
                    AND event.EventKey NOT LIKE 'offer:%:Withdrawn'
                    AND NOT EXISTS (SELECT 1 FROM roamly.Notifications email
                        WHERE email.AccountId = event.AccountId AND email.EventKey = event.EventKey AND email.Channel = 'Email');
            END
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS roamly.TR_Notifications_WorkflowEmail;");
}
