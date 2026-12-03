using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartidasWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdministrativeAuditV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                EXEC(N'CREATE TRIGGER [dbo].[TR_AuditoriaLogs_SoloInsercion]
                    ON [dbo].[AuditoriaLogs] AFTER UPDATE, DELETE AS
                    BEGIN
                        SET NOCOUNT ON;
                        IF EXISTS (SELECT 1 FROM deleted)
                            THROW 51074, ''La bitácora solo admite inserciones.'', 1;
                    END');
                """);

            migrationBuilder.CreateIndex(
                name: "IX_AuditoriaLogs_FechaUtc_AuditoriaLogId",
                schema: "dbo",
                table: "AuditoriaLogs",
                columns: new[] { "FechaUtc", "AuditoriaLogId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER [dbo].[TR_AuditoriaLogs_SoloInsercion];");

            migrationBuilder.DropIndex(
                name: "IX_AuditoriaLogs_FechaUtc_AuditoriaLogId",
                schema: "dbo",
                table: "AuditoriaLogs");
        }
    }
}
