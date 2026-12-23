using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace web.data.Migrations
{
    /// <inheritdoc />
    public partial class AddGlucoseClaims : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GlucoseClaims",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    MemberId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ChangeId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Reference = table.Column<string>(type: "TEXT", maxLength: 40, nullable: true),
                    Lot = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    ManufacturedOn = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    ExpiresOn = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    InsertedOn = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    FailedOn = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Placement = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Issue = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    UsedOverpatch = table.Column<bool>(type: "INTEGER", nullable: true),
                    CleanedSite = table.Column<bool>(type: "INTEGER", nullable: true),
                    PumpErrorMessage = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    MissingValuesFor = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Error11Moment = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    Calibrated = table.Column<bool>(type: "INTEGER", nullable: true),
                    WrongValues = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Description = table.Column<string>(type: "TEXT", maxLength: 400, nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Problem = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    ProblemMessage = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Attempts = table.Column<int>(type: "INTEGER", nullable: false),
                    NextAttemptAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    FilledAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    FilledFieldsJson = table.Column<string>(type: "TEXT", maxLength: 20000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GlucoseClaims", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GlucoseClaims_MemberId_CreatedAt",
                table: "GlucoseClaims",
                columns: new[] { "MemberId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GlucoseClaims");
        }
    }
}
