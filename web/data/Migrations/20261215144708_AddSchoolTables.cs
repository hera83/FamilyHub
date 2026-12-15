using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace web.data.Migrations
{
    /// <inheritdoc />
    public partial class AddSchoolTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SchoolCalendarCaches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ScheduleId = table.Column<Guid>(type: "TEXT", nullable: false),
                    FetchedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Source = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    Events = table.Column<string>(type: "TEXT", maxLength: 16777216, nullable: false),
                    Changes = table.Column<string>(type: "TEXT", maxLength: 16777216, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolCalendarCaches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SchoolSchedules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    MemberId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Level = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Grade = table.Column<int>(type: "INTEGER", nullable: false),
                    ClassLetter = table.Column<string>(type: "TEXT", maxLength: 2, nullable: true),
                    Position = table.Column<int>(type: "INTEGER", nullable: false),
                    FeedUrl = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    Subjects = table.Column<string>(type: "TEXT", maxLength: 1048576, nullable: false),
                    Periods = table.Column<string>(type: "TEXT", maxLength: 1048576, nullable: false),
                    Cells = table.Column<string>(type: "TEXT", maxLength: 1048576, nullable: false),
                    Adjustments = table.Column<string>(type: "TEXT", maxLength: 1048576, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolSchedules", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SchoolCalendarCaches_ScheduleId",
                table: "SchoolCalendarCaches",
                column: "ScheduleId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SchoolSchedules_Position",
                table: "SchoolSchedules",
                column: "Position");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SchoolCalendarCaches");

            migrationBuilder.DropTable(
                name: "SchoolSchedules");
        }
    }
}
