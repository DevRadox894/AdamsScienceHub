using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdamsScienceHub.Migrations
{
    /// <inheritdoc />
    public partial class AcademicProfileAndJambFlow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AcademicLevel",
                table: "Users",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AcademicProfileCompleted",
                table: "Users",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "InstitutionName",
                table: "Users",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InstitutionType",
                table: "Users",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IntendedCourse",
                table: "Users",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AcademicLevel",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "AcademicProfileCompleted",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "InstitutionName",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "InstitutionType",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "IntendedCourse",
                table: "Users");
        }
    }
}
