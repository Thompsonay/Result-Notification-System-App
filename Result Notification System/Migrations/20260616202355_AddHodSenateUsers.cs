using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Result_Notification_System.Migrations
{
    /// <inheritdoc />
    public partial class AddHodSenateUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "HodUserId",
                table: "Students",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HodUserId",
                table: "Results",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Level",
                table: "Results",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SenateComment",
                table: "Results",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Results",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "AdminUnit",
                table: "AdminUsers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StaffId",
                table: "AdminUsers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "HodUsers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Username = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StaffId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HodPosition = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Faculty = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Department = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HodUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SenateUsers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Username = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StaffId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SenateRole = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Faculty = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SenateUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SenateVotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ResultId = table.Column<int>(type: "int", nullable: false),
                    SenateUserId = table.Column<int>(type: "int", nullable: false),
                    Vote = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VotedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SenateVotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SenateVotes_Results_ResultId",
                        column: x => x.ResultId,
                        principalTable: "Results",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SenateVotes_SenateUsers_SenateUserId",
                        column: x => x.SenateUserId,
                        principalTable: "SenateUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Students_HodUserId",
                table: "Students",
                column: "HodUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Results_HodUserId",
                table: "Results",
                column: "HodUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SenateVotes_ResultId",
                table: "SenateVotes",
                column: "ResultId");

            migrationBuilder.CreateIndex(
                name: "IX_SenateVotes_SenateUserId",
                table: "SenateVotes",
                column: "SenateUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Results_HodUsers_HodUserId",
                table: "Results",
                column: "HodUserId",
                principalTable: "HodUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Students_HodUsers_HodUserId",
                table: "Students",
                column: "HodUserId",
                principalTable: "HodUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Results_HodUsers_HodUserId",
                table: "Results");

            migrationBuilder.DropForeignKey(
                name: "FK_Students_HodUsers_HodUserId",
                table: "Students");

            migrationBuilder.DropTable(
                name: "HodUsers");

            migrationBuilder.DropTable(
                name: "SenateVotes");

            migrationBuilder.DropTable(
                name: "SenateUsers");

            migrationBuilder.DropIndex(
                name: "IX_Students_HodUserId",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_Results_HodUserId",
                table: "Results");

            migrationBuilder.DropColumn(
                name: "HodUserId",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "HodUserId",
                table: "Results");

            migrationBuilder.DropColumn(
                name: "Level",
                table: "Results");

            migrationBuilder.DropColumn(
                name: "SenateComment",
                table: "Results");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Results");

            migrationBuilder.DropColumn(
                name: "AdminUnit",
                table: "AdminUsers");

            migrationBuilder.DropColumn(
                name: "StaffId",
                table: "AdminUsers");
        }
    }
}
