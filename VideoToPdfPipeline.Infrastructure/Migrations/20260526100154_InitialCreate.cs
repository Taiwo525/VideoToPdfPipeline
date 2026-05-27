using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VideoToPdfPipeline.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TranscriptionJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    VideoUrl = table.Column<string>(type: "TEXT", maxLength: 2048, nullable: false),
                    Platform = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    CurrentStage = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ProgressPercentage = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    VideoFilePath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    AudioFilePath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    TranscriptFilePath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    PdfFilePath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    MetadataJson = table.Column<string>(type: "TEXT", nullable: true),
                    OptionsJson = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    EstimatedTimeRemaining = table.Column<long>(type: "INTEGER", nullable: true),
                    ErrorMessage = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    FailureStage = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TranscriptionJobs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TranscriptionJobs_CreatedAt",
                table: "TranscriptionJobs",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_TranscriptionJobs_ExpiresAt",
                table: "TranscriptionJobs",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_TranscriptionJobs_Status",
                table: "TranscriptionJobs",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_TranscriptionJobs_Status_CreatedAt",
                table: "TranscriptionJobs",
                columns: new[] { "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TranscriptionJobs");
        }
    }
}
