using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HouseHold.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MarketplaceCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AssignedProviderId",
                table: "Jobs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CompletedAt",
                table: "Jobs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_AssignedProviderId",
                table: "Jobs",
                column: "AssignedProviderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Jobs_AssignedProviderId",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "AssignedProviderId",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "CompletedAt",
                table: "Jobs");
        }
    }
}
