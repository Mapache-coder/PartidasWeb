using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartidasWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class CitizenRequestsV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "CiudadanoId",
                schema: "dbo",
                table: "Expedientes",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.CreateTable(
                name: "SolicitudesCiudadanas",
                schema: "dbo",
                columns: table => new
                {
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitanteId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ActaRegistralId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaveIdempotencia = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Copias = table.Column<int>(type: "int", nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    ReservaHastaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    OrdenId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PagoIncierto = table.Column<bool>(type: "bit", nullable: false),
                    ConciliacionExcepcional = table.Column<bool>(type: "bit", nullable: false),
                    PagoConfirmadoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PlazoHastaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudesCiudadanas", x => x.ExpedienteId);
                    table.UniqueConstraint("AK_SolicitudesCiudadanas_ExpedienteId_SolicitanteId_ActaRegistralId", x => new { x.ExpedienteId, x.SolicitanteId, x.ActaRegistralId });
                    table.CheckConstraint("CK_Solicitud_Copias", "[Copias] = 1");
                    table.CheckConstraint("CK_Solicitud_Tarifa", "[Importe] = 13.40 AND [Moneda] = 'PEN'");
                    table.ForeignKey(
                        name: "FK_SolicitudesCiudadanas_ActasRegistrales_ActaRegistralId",
                        column: x => x.ActaRegistralId,
                        principalSchema: "dbo",
                        principalTable: "ActasRegistrales",
                        principalColumn: "ActaRegistralId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesCiudadanas_Expedientes_ExpedienteId",
                        column: x => x.ExpedienteId,
                        principalSchema: "dbo",
                        principalTable: "Expedientes",
                        principalColumn: "ExpedienteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CuposSolicitudes",
                schema: "dbo",
                columns: table => new
                {
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitanteId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ActaRegistralId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Posicion = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuposSolicitudes", x => x.ExpedienteId);
                    table.CheckConstraint("CK_Cupo_Posicion", "[Posicion] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_CuposSolicitudes_SolicitudesCiudadanas_ExpedienteId_SolicitanteId_ActaRegistralId",
                        columns: x => new { x.ExpedienteId, x.SolicitanteId, x.ActaRegistralId },
                        principalSchema: "dbo",
                        principalTable: "SolicitudesCiudadanas",
                        principalColumns: new[] { "ExpedienteId", "SolicitanteId", "ActaRegistralId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HechosSolicitudes",
                schema: "dbo",
                columns: table => new
                {
                    Tipo = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Referencia = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrdenId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OcurridoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: true),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    Correlacion = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Resultado = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HechosSolicitudes", x => new { x.Tipo, x.Referencia });
                    table.ForeignKey(
                        name: "FK_HechosSolicitudes_SolicitudesCiudadanas_ExpedienteId",
                        column: x => x.ExpedienteId,
                        principalSchema: "dbo",
                        principalTable: "SolicitudesCiudadanas",
                        principalColumn: "ExpedienteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CuposSolicitudes_ExpedienteId_SolicitanteId_ActaRegistralId",
                schema: "dbo",
                table: "CuposSolicitudes",
                columns: new[] { "ExpedienteId", "SolicitanteId", "ActaRegistralId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CuposSolicitudes_SolicitanteId_ActaRegistralId",
                schema: "dbo",
                table: "CuposSolicitudes",
                columns: new[] { "SolicitanteId", "ActaRegistralId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CuposSolicitudes_SolicitanteId_Posicion",
                schema: "dbo",
                table: "CuposSolicitudes",
                columns: new[] { "SolicitanteId", "Posicion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HechosSolicitudes_ExpedienteId",
                schema: "dbo",
                table: "HechosSolicitudes",
                column: "ExpedienteId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesCiudadanas_ActaRegistralId",
                schema: "dbo",
                table: "SolicitudesCiudadanas",
                column: "ActaRegistralId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesCiudadanas_OrdenId",
                schema: "dbo",
                table: "SolicitudesCiudadanas",
                column: "OrdenId",
                unique: true,
                filter: "[OrdenId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesCiudadanas_SolicitanteId_ClaveIdempotencia",
                schema: "dbo",
                table: "SolicitudesCiudadanas",
                columns: new[] { "SolicitanteId", "ClaveIdempotencia" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM dbo.SolicitudesCiudadanas)
                    OR EXISTS (SELECT 1 FROM dbo.Expedientes WHERE DATALENGTH(CiudadanoId) > 40)
                    THROW 51066, 'La reversión perdería solicitudes ciudadanas o sus identificadores.', 1;
                """);

            migrationBuilder.DropTable(
                name: "CuposSolicitudes",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "HechosSolicitudes",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "SolicitudesCiudadanas",
                schema: "dbo");

            migrationBuilder.AlterColumn<string>(
                name: "CiudadanoId",
                schema: "dbo",
                table: "Expedientes",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450);
        }
    }
}
