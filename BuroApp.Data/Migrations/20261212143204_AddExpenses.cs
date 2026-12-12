using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuroApp.Data.Migrations;

/// <inheritdoc />
public partial class _20261212143204_AddExpenses : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Expenses",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CaseFileId = table.Column<int>(type: "int", nullable: false),
                Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                ExpenseDate = table.Column<DateOnly>(type: "date", nullable: false),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ReceiptNo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                IsReimbursed = table.Column<bool>(type: "bit", nullable: false),
                ReimbursedDate = table.Column<DateOnly>(type: "date", nullable: true),
                RecordedByUserId = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Expenses", x => x.Id);
                table.ForeignKey(
                    name: "FK_Expenses_Cases_CaseFileId",
                    column: x => x.CaseFileId,
                    principalTable: "Cases",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Expenses_Users_RecordedByUserId",
                    column: x => x.RecordedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Expenses_CaseFileId",
            table: "Expenses",
            column: "CaseFileId");

        migrationBuilder.CreateIndex(
            name: "IX_Expenses_RecordedByUserId",
            table: "Expenses",
            column: "RecordedByUserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Expenses");
    }
}
