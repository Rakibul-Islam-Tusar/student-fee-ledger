using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentFeeLedger.Api.Database.Migrations;

public partial class ReceiptNumberTenDigit : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_ReceiptCounter_LastSerial",
            table: "ReceiptCounters");

        migrationBuilder.AddCheckConstraint(
            name: "CK_ReceiptCounter_LastSerial",
            table: "ReceiptCounters",
            sql: "\"LastSerial\" >= 0 AND \"LastSerial\" <= 9999999");

    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_ReceiptCounter_LastSerial",
            table: "ReceiptCounters");

        migrationBuilder.AddCheckConstraint(
            name: "CK_ReceiptCounter_LastSerial",
            table: "ReceiptCounters",
            sql: "\"LastSerial\" >= 0 AND \"LastSerial\" <= 99999");
    }
}
