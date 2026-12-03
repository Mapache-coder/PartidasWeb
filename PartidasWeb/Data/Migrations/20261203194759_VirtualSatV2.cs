using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartidasWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class VirtualSatV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "PagoVirtual",
                schema: "dbo",
                table: "SolicitudesCiudadanas",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MotivoControlado",
                schema: "dbo",
                table: "DevolucionesSatV2",
                type: "int",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Devolucion_MotivoControlado",
                schema: "dbo",
                table: "DevolucionesSatV2",
                sql: "[MotivoControlado] IS NULL OR ([Excepcional] = 0 AND [MotivoControlado] IN (1,2,3,4)) OR ([Excepcional] = 1 AND [MotivoControlado] IN (5,6))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Devolucion_MotivoControlado",
                schema: "dbo",
                table: "DevolucionesSatV2");

            migrationBuilder.DropColumn(
                name: "PagoVirtual",
                schema: "dbo",
                table: "SolicitudesCiudadanas");

            migrationBuilder.DropColumn(
                name: "MotivoControlado",
                schema: "dbo",
                table: "DevolucionesSatV2");
        }
    }
}
