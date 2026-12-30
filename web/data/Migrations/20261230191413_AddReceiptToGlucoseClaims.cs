using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace web.data.Migrations
{
    /// <inheritdoc />
    public partial class AddReceiptToGlucoseClaims : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReceiptReference",
                table: "GlucoseClaims",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptRequestId",
                table: "GlucoseClaims",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptResponse",
                table: "GlucoseClaims",
                type: "TEXT",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptText",
                table: "GlucoseClaims",
                type: "TEXT",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SentAt",
                table: "GlucoseClaims",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReceiptReference",
                table: "GlucoseClaims");

            migrationBuilder.DropColumn(
                name: "ReceiptRequestId",
                table: "GlucoseClaims");

            migrationBuilder.DropColumn(
                name: "ReceiptResponse",
                table: "GlucoseClaims");

            migrationBuilder.DropColumn(
                name: "ReceiptText",
                table: "GlucoseClaims");

            migrationBuilder.DropColumn(
                name: "SentAt",
                table: "GlucoseClaims");
        }
    }
}
