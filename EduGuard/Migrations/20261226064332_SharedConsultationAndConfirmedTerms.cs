using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduGuard.Migrations
{
    /// <inheritdoc />
    public partial class SharedConsultationAndConfirmedTerms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ConsultedAtUtc",
                table: "Consultations",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "FollowUpDate",
                table: "Consultations",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSimulation",
                table: "Consultations",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "NextAction",
                table: "Consultations",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SharedResponse",
                table: "Consultations",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SimulationKey",
                table: "Consultations",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StudentQuestion",
                table: "Consultations",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Title",
                table: "Consultations",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ConfirmedAcademicTerms",
                columns: table => new
                {
                    Term = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ConfirmedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfirmedAcademicTerms", x => x.Term);
                });

            migrationBuilder.CreateIndex(
                name: "UX_Consultations_SimulationKey",
                table: "Consultations",
                column: "SimulationKey",
                unique: true,
                filter: "[SimulationKey] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfirmedAcademicTerms");

            migrationBuilder.DropIndex(
                name: "UX_Consultations_SimulationKey",
                table: "Consultations");

            migrationBuilder.DropColumn(
                name: "ConsultedAtUtc",
                table: "Consultations");

            migrationBuilder.DropColumn(
                name: "FollowUpDate",
                table: "Consultations");

            migrationBuilder.DropColumn(
                name: "IsSimulation",
                table: "Consultations");

            migrationBuilder.DropColumn(
                name: "NextAction",
                table: "Consultations");

            migrationBuilder.DropColumn(
                name: "SharedResponse",
                table: "Consultations");

            migrationBuilder.DropColumn(
                name: "SimulationKey",
                table: "Consultations");

            migrationBuilder.DropColumn(
                name: "StudentQuestion",
                table: "Consultations");

            migrationBuilder.DropColumn(
                name: "Title",
                table: "Consultations");
        }
    }
}
