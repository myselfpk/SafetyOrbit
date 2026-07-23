using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SafetyOrbit.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddControlledMedicalCoding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "WhoDrugCode",
                table: "CaseSuspectProductDetails",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhoDrugDictionaryVersion",
                table: "CaseSuspectProductDetails",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MedDraCode",
                table: "CaseAdverseEventDetails",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MedDraLowestLevelTerm",
                table: "CaseAdverseEventDetails",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MedDraPreferredTerm",
                table: "CaseAdverseEventDetails",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MedDraVersion",
                table: "CaseAdverseEventDetails",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WhoDrugCode",
                table: "CaseSuspectProductDetails");

            migrationBuilder.DropColumn(
                name: "WhoDrugDictionaryVersion",
                table: "CaseSuspectProductDetails");

            migrationBuilder.DropColumn(
                name: "MedDraCode",
                table: "CaseAdverseEventDetails");

            migrationBuilder.DropColumn(
                name: "MedDraLowestLevelTerm",
                table: "CaseAdverseEventDetails");

            migrationBuilder.DropColumn(
                name: "MedDraPreferredTerm",
                table: "CaseAdverseEventDetails");

            migrationBuilder.DropColumn(
                name: "MedDraVersion",
                table: "CaseAdverseEventDetails");
        }
    }
}
