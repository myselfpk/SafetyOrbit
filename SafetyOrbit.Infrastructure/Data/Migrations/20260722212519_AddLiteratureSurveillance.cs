using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SafetyOrbit.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLiteratureSurveillance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LiteratureRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LiteratureNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SourceDatabase = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SearchStrategy = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    SearchFromDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SearchToDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IdentifiedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ArticleTitle = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Authors = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Journal = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PublicationYear = table.Column<int>(type: "int", nullable: true),
                    Doi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Pmid = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Citation = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    AbstractText = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    ProductName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    EventTerm = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    IsPotentialSafetyCase = table.Column<bool>(type: "bit", nullable: false),
                    IsDuplicate = table.Column<bool>(type: "bit", nullable: false),
                    DuplicateOfLiteratureRecordId = table.Column<long>(type: "bigint", nullable: true),
                    ScreeningStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ScreeningDecision = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    DecisionReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    AssignedReviewerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ScreeningDueDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    LinkedPvCaseId = table.Column<long>(type: "bigint", nullable: true),
                    OriginalFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    StoredFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    FilePath = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ContentType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LiteratureRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LiteratureRecords_LiteratureRecords_DuplicateOfLiteratureRecordId",
                        column: x => x.DuplicateOfLiteratureRecordId,
                        principalTable: "LiteratureRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LiteratureRecords_PvCases_LinkedPvCaseId",
                        column: x => x.LinkedPvCaseId,
                        principalTable: "PvCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LiteratureRecords_Doi",
                table: "LiteratureRecords",
                column: "Doi");

            migrationBuilder.CreateIndex(
                name: "IX_LiteratureRecords_DuplicateOfLiteratureRecordId",
                table: "LiteratureRecords",
                column: "DuplicateOfLiteratureRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_LiteratureRecords_LinkedPvCaseId",
                table: "LiteratureRecords",
                column: "LinkedPvCaseId");

            migrationBuilder.CreateIndex(
                name: "IX_LiteratureRecords_LiteratureNo",
                table: "LiteratureRecords",
                column: "LiteratureNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LiteratureRecords_Pmid",
                table: "LiteratureRecords",
                column: "Pmid");

            migrationBuilder.CreateIndex(
                name: "IX_LiteratureRecords_ScreeningStatus_ScreeningDueDate",
                table: "LiteratureRecords",
                columns: new[] { "ScreeningStatus", "ScreeningDueDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LiteratureRecords");
        }
    }
}
