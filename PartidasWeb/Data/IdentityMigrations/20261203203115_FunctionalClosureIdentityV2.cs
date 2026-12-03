using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartidasWeb.Data.IdentityMigrations
{
    /// <inheritdoc />
    public partial class FunctionalClosureIdentityV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Municipal",
                table: "CitizenSessions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "CitizenEmailDispatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Correlation = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousAddressProtected = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    NextAttemptUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Lease = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CitizenEmailDispatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CitizenEmailDispatches_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CitizenEmailDispatches_NextAttemptUtc",
                table: "CitizenEmailDispatches",
                column: "NextAttemptUtc");

            migrationBuilder.CreateIndex(
                name: "IX_CitizenEmailDispatches_UserId_CreatedUtc",
                table: "CitizenEmailDispatches",
                columns: new[] { "UserId", "CreatedUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CitizenEmailDispatches");

            migrationBuilder.DropColumn(
                name: "Municipal",
                table: "CitizenSessions");
        }
    }
}
