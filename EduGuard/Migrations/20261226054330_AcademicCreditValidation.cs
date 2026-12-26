using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EduGuard.Migrations
{
    /// <inheritdoc />
    public partial class AcademicCreditValidation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AdmissionCohort",
                table: "StudentProfiles",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreditConfirmedAtUtc",
                table: "AcademicResults",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreditConfirmedById",
                table: "AcademicResults",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreditException",
                table: "AcademicResults",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "CreditExceptionReason",
                table: "AcademicResults",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CumulativeGpa",
                table: "AcademicResults",
                type: "decimal(5,4)",
                precision: 5,
                scale: 4,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CreditPolicies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Program = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Cohort = table.Column<int>(type: "int", nullable: false),
                    TotalCredits = table.Column<int>(type: "int", nullable: false),
                    MainSemesters = table.Column<int>(type: "int", nullable: false),
                    IsVerified = table.Column<bool>(type: "bit", nullable: false),
                    ApprovedOverloadLimit = table.Column<int>(type: "int", nullable: true),
                    AllowsUnderloadException = table.Column<bool>(type: "bit", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CreditPolicies", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "CreditPolicies",
                columns: new[] { "Id", "AllowsUnderloadException", "ApprovedOverloadLimit", "Cohort", "IsVerified", "MainSemesters", "Program", "Source", "TotalCredits" },
                values: new object[,]
                {
                    { 1, false, null, 0, false, 8, "Công nghệ thông tin", "EduGuard · 126 tín chỉ do người dùng cung cấp", 126 },
                    { 2, false, null, 0, false, 8, "Quản trị kinh doanh", null, 123 },
                    { 3, false, null, 0, false, 8, "Công nghệ kỹ thuật ô tô", null, 135 },
                    { 4, false, null, 0, false, 8, "Logistics và Quản lý chuỗi cung ứng", null, 125 },
                    { 5, false, null, 0, false, 8, "Kế Toán", null, 122 },
                    { 6, false, null, 0, false, 8, "Quản trị khách sạn", null, 124 },
                    { 7, false, null, 0, false, 8, "Luật kinh tế", null, 121 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AcademicResults_CreditConfirmedById",
                table: "AcademicResults",
                column: "CreditConfirmedById");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AcademicResults_CumulativeGpa",
                table: "AcademicResults",
                sql: "[CumulativeGpa] IS NULL OR [CumulativeGpa] BETWEEN 0 AND 4");

            migrationBuilder.CreateIndex(
                name: "IX_CreditPolicies_Program_Cohort",
                table: "CreditPolicies",
                columns: new[] { "Program", "Cohort" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AcademicResults_Accounts_CreditConfirmedById",
                table: "AcademicResults",
                column: "CreditConfirmedById",
                principalTable: "Accounts",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AcademicResults_Accounts_CreditConfirmedById",
                table: "AcademicResults");

            migrationBuilder.DropTable(
                name: "CreditPolicies");

            migrationBuilder.DropIndex(
                name: "IX_AcademicResults_CreditConfirmedById",
                table: "AcademicResults");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AcademicResults_CumulativeGpa",
                table: "AcademicResults");

            migrationBuilder.DropColumn(
                name: "AdmissionCohort",
                table: "StudentProfiles");

            migrationBuilder.DropColumn(
                name: "CreditConfirmedAtUtc",
                table: "AcademicResults");

            migrationBuilder.DropColumn(
                name: "CreditConfirmedById",
                table: "AcademicResults");

            migrationBuilder.DropColumn(
                name: "CreditException",
                table: "AcademicResults");

            migrationBuilder.DropColumn(
                name: "CreditExceptionReason",
                table: "AcademicResults");

            migrationBuilder.DropColumn(
                name: "CumulativeGpa",
                table: "AcademicResults");
        }
    }
}
