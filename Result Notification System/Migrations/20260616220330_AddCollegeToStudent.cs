using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Result_Notification_System.Migrations
{
    /// <inheritdoc />
    public partial class AddCollegeToStudent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Programme",
                table: "Students",
                newName: "College");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "College",
                table: "Students",
                newName: "Programme");
        }
    }
}
