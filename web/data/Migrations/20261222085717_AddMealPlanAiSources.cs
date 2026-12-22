using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace web.data.Migrations
{
    /// <inheritdoc />
    public partial class AddMealPlanAiSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "UseMambeno",
                table: "MealPlanAiPreferences",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "UseOwnDishes",
                table: "MealPlanAiPreferences",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "UseRecipeBook",
                table: "MealPlanAiPreferences",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UseMambeno",
                table: "MealPlanAiPreferences");

            migrationBuilder.DropColumn(
                name: "UseOwnDishes",
                table: "MealPlanAiPreferences");

            migrationBuilder.DropColumn(
                name: "UseRecipeBook",
                table: "MealPlanAiPreferences");
        }
    }
}
