using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roamly.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class BilingualOfferContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AvailabilityArabic",
                schema: "roamly",
                table: "SupplierServices",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DescriptionArabic",
                schema: "roamly",
                table: "SupplierServices",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TitleArabic",
                schema: "roamly",
                table: "SupplierServices",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DetailsArabic",
                schema: "roamly",
                table: "PackageDays",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MealsArabic",
                schema: "roamly",
                table: "PackageDays",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TitleArabic",
                schema: "roamly",
                table: "PackageDays",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TransportArabic",
                schema: "roamly",
                table: "PackageDays",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ActivityArabic",
                schema: "roamly",
                table: "CoordinationRequests",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DescriptionArabic",
                schema: "roamly",
                table: "AgencyPackages",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DropoffArabic",
                schema: "roamly",
                table: "AgencyPackages",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PickupArabic",
                schema: "roamly",
                table: "AgencyPackages",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TitleArabic",
                schema: "roamly",
                table: "AgencyPackages",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE s
                SET TitleArabic = copy.TitleArabic, AvailabilityArabic = copy.AvailabilityArabic,
                    DescriptionArabic = SUBSTRING(s.Description, CHARINDEX(N' / ', s.Description) + 3, 2000),
                    Description = LEFT(s.Description, CHARINDEX(N' / ', s.Description) - 1)
                FROM roamly.SupplierServices s
                JOIN (VALUES
                    (N'Ajloun Castle and Its Watchtowers', N'قلعة عجلون وأبراجها', N'الساعة 11:00 بتوقيت الأردن. التجمّع خارج مدخل زوّار القلعة.'),
                    (N'Walk the Forest Trails of Ajloun', N'مشي على دروب غابات عجلون', N'الساعة 09:00 بتوقيت الأردن. تأكّدوا من حالة المسار قبل الانطلاق.'),
                    (N'Maqluba at the Ajloun Family Table', N'مقلوبة على سفرة عجلونية', NULL)
                ) copy(Title, TitleArabic, AvailabilityArabic) ON copy.Title = s.Title
                WHERE CHARINDEX(N' / ', s.Description) > 0;

                UPDATE p
                SET TitleArabic = N'عجلون بين الغابة والقلعة والسفرة',
                    PickupArabic = N'08:00 · نقطة التجمّع في عمّان',
                    DropoffArabic = N'18:00 · العودة إلى نقطة التجمّع نفسها في عمّان',
                    DescriptionArabic = SUBSTRING(p.Description, CHARINDEX(N' / ', p.Description) + 3, 2000),
                    Description = LEFT(p.Description, CHARINDEX(N' / ', p.Description) - 1)
                FROM roamly.AgencyPackages p
                WHERE p.Title = N'Ajloun Forest, Castle & Family Table' AND CHARINDEX(N' / ', p.Description) > 0;

                UPDATE d
                SET TitleArabic = N'الغابة والقلعة والمقلوبة',
                    DetailsArabic = SUBSTRING(d.Details, CHARINDEX(N' / ', d.Details) + 3, 2000),
                    Details = LEFT(d.Details, CHARINDEX(N' / ', d.Details) - 1),
                    TransportArabic = N'حافلة صغيرة ذهابًا وإيابًا بين عمّان وعجلون',
                    MealsArabic = N'غداء مقلوبة بنحضّره مع المضيفة'
                FROM roamly.PackageDays d JOIN roamly.AgencyPackages p ON p.PackageId = d.PackageId
                WHERE p.Title = N'Ajloun Forest, Castle & Family Table' AND d.Title = N'Forest, castle and maqluba'
                    AND CHARINDEX(N' / ', d.Details) > 0;

                UPDATE r
                SET ActivityArabic = copy.ActivityArabic
                FROM roamly.CoordinationRequests r JOIN roamly.AgencyPackages p ON p.PackageId = r.PackageId
                JOIN (VALUES
                    (N'Ajloun forest walk', N'مشي في غابات عجلون'),
                    (N'Ajloun Castle visit', N'زيارة قلعة عجلون'),
                    (N'Cook maqluba with a local host', N'طبخ المقلوبة مع مضيفة محلية')
                ) copy(Activity, ActivityArabic) ON copy.Activity = r.Activity
                WHERE p.Title = N'Ajloun Forest, Castle & Family Table';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AvailabilityArabic",
                schema: "roamly",
                table: "SupplierServices");

            migrationBuilder.DropColumn(
                name: "DescriptionArabic",
                schema: "roamly",
                table: "SupplierServices");

            migrationBuilder.DropColumn(
                name: "TitleArabic",
                schema: "roamly",
                table: "SupplierServices");

            migrationBuilder.DropColumn(
                name: "DetailsArabic",
                schema: "roamly",
                table: "PackageDays");

            migrationBuilder.DropColumn(
                name: "MealsArabic",
                schema: "roamly",
                table: "PackageDays");

            migrationBuilder.DropColumn(
                name: "TitleArabic",
                schema: "roamly",
                table: "PackageDays");

            migrationBuilder.DropColumn(
                name: "TransportArabic",
                schema: "roamly",
                table: "PackageDays");

            migrationBuilder.DropColumn(
                name: "ActivityArabic",
                schema: "roamly",
                table: "CoordinationRequests");

            migrationBuilder.DropColumn(
                name: "DescriptionArabic",
                schema: "roamly",
                table: "AgencyPackages");

            migrationBuilder.DropColumn(
                name: "DropoffArabic",
                schema: "roamly",
                table: "AgencyPackages");

            migrationBuilder.DropColumn(
                name: "PickupArabic",
                schema: "roamly",
                table: "AgencyPackages");

            migrationBuilder.DropColumn(
                name: "TitleArabic",
                schema: "roamly",
                table: "AgencyPackages");
        }
    }
}
