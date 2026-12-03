using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartidasWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class NotificationObligationsV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AvisosTramite_Tipo_HechoId_DestinatarioId",
                schema: "dbo",
                table: "AvisosTramite");

            migrationBuilder.AddColumn<string>(
                name: "Ambito",
                schema: "dbo",
                table: "AvisosTramite",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: false,
                defaultValue: "Ciudadano");

            // The earlier alerts did not store the obligation that produced them.
            migrationBuilder.Sql("""
                UPDATE [dbo].[AvisosTramite]
                SET [Ambito] = 'HistoricoInstitucional'
                WHERE [Tipo] IN ('Alerta24', 'Alerta36', 'Vencimiento48');
                """);

            migrationBuilder.CreateIndex(
                name: "IX_AvisosTramite_Tipo_HechoId_DestinatarioId_Ambito",
                schema: "dbo",
                table: "AvisosTramite",
                columns: new[] { "Tipo", "HechoId", "DestinatarioId", "Ambito" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [dbo].[AvisosTramite] WHERE [Ambito] IN ('Responsable', 'Supervisor'))
                    THROW 51072, 'Existen obligaciones registradas. Preserve su historial antes de revertir la migración.', 1;
                """);

            migrationBuilder.DropIndex(
                name: "IX_AvisosTramite_Tipo_HechoId_DestinatarioId_Ambito",
                schema: "dbo",
                table: "AvisosTramite");

            migrationBuilder.DropColumn(
                name: "Ambito",
                schema: "dbo",
                table: "AvisosTramite");

            migrationBuilder.CreateIndex(
                name: "IX_AvisosTramite_Tipo_HechoId_DestinatarioId",
                schema: "dbo",
                table: "AvisosTramite",
                columns: new[] { "Tipo", "HechoId", "DestinatarioId" },
                unique: true);
        }
    }
}
