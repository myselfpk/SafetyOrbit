using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SafetyOrbit.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRegulatoryElectronicSignature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SignatureIpAddress",
                table: "CaseRegulatorySubmissions",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SignatureMeaning",
                table: "CaseRegulatorySubmissions",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SignatureRecordHash",
                table: "CaseRegulatorySubmissions",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SignedByUserId",
                table: "CaseRegulatorySubmissions",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SignedByUserName",
                table: "CaseRegulatorySubmissions",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SignedOnUtc",
                table: "CaseRegulatorySubmissions",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SignatureIpAddress",
                table: "CaseRegulatorySubmissions");

            migrationBuilder.DropColumn(
                name: "SignatureMeaning",
                table: "CaseRegulatorySubmissions");

            migrationBuilder.DropColumn(
                name: "SignatureRecordHash",
                table: "CaseRegulatorySubmissions");

            migrationBuilder.DropColumn(
                name: "SignedByUserId",
                table: "CaseRegulatorySubmissions");

            migrationBuilder.DropColumn(
                name: "SignedByUserName",
                table: "CaseRegulatorySubmissions");

            migrationBuilder.DropColumn(
                name: "SignedOnUtc",
                table: "CaseRegulatorySubmissions");
        }
    }
}
