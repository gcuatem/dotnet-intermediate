using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ticketing.WebApp.Migrations;

public partial class AddEmailNotifications : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "EmailNotifications",
            columns: table => new
            {
                TrackingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BookingId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                OperationName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Timestamp = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CustomerEmail = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CustomerName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                OrderAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                Currency = table.Column<string>(type: "nvarchar(max)", nullable: false),
                OrderSummary = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EmailNotifications", x => x.TrackingId);
            });

        migrationBuilder.CreateIndex(
            name: "IX_EmailNotifications_BookingId",
            table: "EmailNotifications",
            column: "BookingId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EmailNotifications");
    }
}
