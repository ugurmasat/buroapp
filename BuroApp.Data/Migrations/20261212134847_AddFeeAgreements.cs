using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuroApp.Data.Migrations;

/// <inheritdoc />
public partial class _20261212134847_AddFeeAgreements : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "FeeAgreements",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CaseFileId = table.Column<int>(type: "int", nullable: false),
                FeeType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                FixedAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                PercentageRate = table.Column<decimal>(type: "decimal(9,4)", nullable: true),
                CaseValue = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                VatRate = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                SignedDate = table.Column<DateOnly>(type: "date", nullable: false),
                Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FeeAgreements", x => x.Id);
                table.ForeignKey(
                    name: "FK_FeeAgreements_Cases_CaseFileId",
                    column: x => x.CaseFileId,
                    principalTable: "Cases",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Installments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                FeeAgreementId = table.Column<int>(type: "int", nullable: false),
                InstallmentNo = table.Column<int>(type: "int", nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Installments", x => x.Id);
                table.ForeignKey(
                    name: "FK_Installments_FeeAgreements_FeeAgreementId",
                    column: x => x.FeeAgreementId,
                    principalTable: "FeeAgreements",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_FeeAgreements_CaseFileId",
            table: "FeeAgreements",
            column: "CaseFileId");

        migrationBuilder.CreateIndex(
            name: "IX_Installments_FeeAgreementId",
            table: "Installments",
            column: "FeeAgreementId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Installments");

        migrationBuilder.DropTable(
            name: "FeeAgreements");
    }
}
