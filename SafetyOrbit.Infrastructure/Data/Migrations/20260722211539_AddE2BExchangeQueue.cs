using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SafetyOrbit.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddE2BExchangeQueue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "E2BTransmissions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PvCaseId = table.Column<long>(type: "bigint", nullable: true),
                    CaseRegulatorySubmissionId = table.Column<long>(type: "bigint", nullable: true),
                    MessageId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Direction = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MessageType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PayloadHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PayloadXml = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    QueuedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SentOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AcknowledgedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AcknowledgementCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AcknowledgementMessage = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ValidationErrors = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    AttemptCount = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_E2BTransmissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_E2BTransmissions_CaseRegulatorySubmissions_CaseRegulatorySubmissionId",
                        column: x => x.CaseRegulatorySubmissionId,
                        principalTable: "CaseRegulatorySubmissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_E2BTransmissions_PvCases_PvCaseId",
                        column: x => x.PvCaseId,
                        principalTable: "PvCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_E2BTransmissions_CaseRegulatorySubmissionId",
                table: "E2BTransmissions",
                column: "CaseRegulatorySubmissionId");

            migrationBuilder.CreateIndex(
                name: "IX_E2BTransmissions_Direction_Status_QueuedOnUtc",
                table: "E2BTransmissions",
                columns: new[] { "Direction", "Status", "QueuedOnUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_E2BTransmissions_MessageId",
                table: "E2BTransmissions",
                column: "MessageId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_E2BTransmissions_PvCaseId",
                table: "E2BTransmissions",
                column: "PvCaseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "E2BTransmissions");
        }
    }
}
