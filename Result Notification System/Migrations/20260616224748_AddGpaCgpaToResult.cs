using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Result_Notification_System.Migrations
{
    /// <inheritdoc />
    public partial class AddGpaCgpaToResult : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CGPA",
                table: "Results",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "GPA",
                table: "Results",
                type: "decimal(18,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CGPA",
                table: "Results");

            migrationBuilder.DropColumn(
                name: "GPA",
                table: "Results");
        }
    }
}
