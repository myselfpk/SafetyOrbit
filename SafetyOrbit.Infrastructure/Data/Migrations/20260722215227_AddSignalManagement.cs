using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SafetyOrbit.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSignalManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SafetySignals",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SignalNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ProductName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    EventTerm = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DetectedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CaseCount = table.Column<int>(type: "int", nullable: false),
                    SeriousCaseCount = table.Column<int>(type: "int", nullable: false),
                    Prr = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Ror = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Priority = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    DueDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ValidationConclusion = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Assessment = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    BenefitRiskImpact = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    RecommendedAction = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    FinalDecision = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ClosedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ApprovedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovalMeaning = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    ApprovalHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SafetySignals", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SignalEvidence",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SafetySignalId = table.Column<long>(type: "bigint", nullable: false),
                    EvidenceType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PvCaseId = table.Column<long>(type: "bigint", nullable: true),
                    Reference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SignalEvidence", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SignalEvidence_PvCases_PvCaseId",
                        column: x => x.PvCaseId,
                        principalTable: "PvCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SignalEvidence_SafetySignals_SafetySignalId",
                        column: x => x.SafetySignalId,
                        principalTable: "SafetySignals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SafetySignals_ProductName_EventTerm",
                table: "SafetySignals",
                columns: new[] { "ProductName", "EventTerm" });

            migrationBuilder.CreateIndex(
                name: "IX_SafetySignals_SignalNo",
                table: "SafetySignals",
                column: "SignalNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SafetySignals_Status_Priority_DueDate",
                table: "SafetySignals",
                columns: new[] { "Status", "Priority", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_SignalEvidence_PvCaseId",
                table: "SignalEvidence",
                column: "PvCaseId");

            migrationBuilder.CreateIndex(
                name: "IX_SignalEvidence_SafetySignalId_PvCaseId",
                table: "SignalEvidence",
                columns: new[] { "SafetySignalId", "PvCaseId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SignalEvidence");

            migrationBuilder.DropTable(
                name: "SafetySignals");
        }
    }
}
