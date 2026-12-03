using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartidasWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class PaidRequestProcessingV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AtencionesPagadas",
                schema: "dbo",
                columns: table => new
                {
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    TrabajadorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginalPreparadoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AtencionesPagadas", x => x.ExpedienteId);
                    table.CheckConstraint("CK_Atencion_Recursos", "([Estado] = 'Cola' AND [TrabajadorId] IS NULL AND [OriginalPreparadoId] IS NULL) OR ([Estado] = 'Asignada' AND [TrabajadorId] IS NOT NULL AND [OriginalPreparadoId] IS NULL) OR ([Estado] = 'Preparada' AND [OriginalPreparadoId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_AtencionesPagadas_OriginalesDigitales_OriginalPreparadoId",
                        column: x => x.OriginalPreparadoId,
                        principalSchema: "dbo",
                        principalTable: "OriginalesDigitales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AtencionesPagadas_SolicitudesCiudadanas_ExpedienteId",
                        column: x => x.ExpedienteId,
                        principalSchema: "dbo",
                        principalTable: "SolicitudesCiudadanas",
                        principalColumn: "ExpedienteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DisponibilidadAtencion",
                schema: "dbo",
                columns: table => new
                {
                    TrabajadorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Disponible = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DisponibilidadAtencion", x => x.TrabajadorId);
                });

            migrationBuilder.CreateTable(
                name: "HistorialAtencion",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TrabajadorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ActorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Operacion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Correlacion = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistorialAtencion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HistorialAtencion_AtencionesPagadas_ExpedienteId",
                        column: x => x.ExpedienteId,
                        principalSchema: "dbo",
                        principalTable: "AtencionesPagadas",
                        principalColumn: "ExpedienteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AtencionesPagadas_Estado_TrabajadorId",
                schema: "dbo",
                table: "AtencionesPagadas",
                columns: new[] { "Estado", "TrabajadorId" });

            migrationBuilder.CreateIndex(
                name: "IX_AtencionesPagadas_OriginalPreparadoId",
                schema: "dbo",
                table: "AtencionesPagadas",
                column: "OriginalPreparadoId");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialAtencion_ExpedienteId_FechaUtc",
                schema: "dbo",
                table: "HistorialAtencion",
                columns: new[] { "ExpedienteId", "FechaUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM dbo.AtencionesPagadas) OR EXISTS (SELECT 1 FROM dbo.DisponibilidadAtencion)
                    THROW 51068, 'La reversión eliminaría expedientes preparados, asignaciones o datos de disponibilidad.', 1;
                """);

            migrationBuilder.DropTable(
                name: "DisponibilidadAtencion",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "HistorialAtencion",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "AtencionesPagadas",
                schema: "dbo");
        }
    }
}
