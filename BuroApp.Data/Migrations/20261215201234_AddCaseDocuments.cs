using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuroApp.Data.Migrations;

/// <inheritdoc />
public partial class _20261215201234_AddCaseDocuments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CaseDocuments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CaseFileId = table.Column<int>(type: "int", nullable: false),
                FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                StoredPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                UploadedByUserId = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CaseDocuments", x => x.Id);
                table.ForeignKey(
                    name: "FK_CaseDocuments_Cases_CaseFileId",
                    column: x => x.CaseFileId,
                    principalTable: "Cases",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_CaseDocuments_Users_UploadedByUserId",
                    column: x => x.UploadedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CaseDocuments_CaseFileId",
            table: "CaseDocuments",
            column: "CaseFileId");

        migrationBuilder.CreateIndex(
            name: "IX_CaseDocuments_UploadedByUserId",
            table: "CaseDocuments",
            column: "UploadedByUserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CaseDocuments");
    }
}
