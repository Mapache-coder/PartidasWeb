using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartidasWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class SimulatedSatRefundsV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DevolucionesSatV2",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrdenId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CobroRef = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TipoCobro = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Excepcional = table.Column<bool>(type: "bit", nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Evidencia = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    AutorizadorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    EjecutorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ClaveEjecucion = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CompletadaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DevolucionesSatV2", x => x.Id);
                    table.CheckConstraint("CK_Devolucion_Cobro", "[TipoCobro] = 'PagoConfirmado' AND [Importe] > 0 AND [Moneda] = 'PEN'");
                    table.CheckConstraint("CK_Devolucion_Estado", "[Estado] IN ('Evaluacion','Denegada','Autorizada','EnEjecucion','Completada') AND (([Estado] IN ('Evaluacion','Denegada') AND [AutorizadorId] IS NULL) OR ([Estado] IN ('Autorizada','EnEjecucion','Completada') AND [AutorizadorId] IS NOT NULL)) AND (([Estado] IN ('EnEjecucion','Completada') AND [EjecutorId] IS NOT NULL AND [ClaveEjecucion] IS NOT NULL AND [EjecutorId] <> [AutorizadorId]) OR ([Estado] NOT IN ('EnEjecucion','Completada') AND [EjecutorId] IS NULL AND [ClaveEjecucion] IS NULL)) AND (([Estado] = 'Completada' AND [CompletadaUtc] IS NOT NULL) OR ([Estado] <> 'Completada' AND [CompletadaUtc] IS NULL))");
                    table.CheckConstraint("CK_Devolucion_Evidencia", "LEN([Motivo]) > 0 AND LEN([Evidencia]) > 0");
                    table.ForeignKey(
                        name: "FK_DevolucionesSatV2_HechosSolicitudes_TipoCobro_CobroRef",
                        columns: x => new { x.TipoCobro, x.CobroRef },
                        principalSchema: "dbo",
                        principalTable: "HechosSolicitudes",
                        principalColumns: new[] { "Tipo", "Referencia" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DevolucionesSatV2_OrdenesSatV2_OrdenId_ExpedienteId",
                        columns: x => new { x.OrdenId, x.ExpedienteId },
                        principalSchema: "dbo",
                        principalTable: "OrdenesSatV2",
                        principalColumns: new[] { "Id", "ExpedienteId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DevolucionesSatV2_SolicitudesCiudadanas_ExpedienteId",
                        column: x => x.ExpedienteId,
                        principalSchema: "dbo",
                        principalTable: "SolicitudesCiudadanas",
                        principalColumn: "ExpedienteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CodigosDevolucionSat",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DevolucionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Referencia = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false),
                    VenceUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Vigente = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CodigosDevolucionSat", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CodigosDevolucionSat_DevolucionesSatV2_DevolucionId",
                        column: x => x.DevolucionId,
                        principalSchema: "dbo",
                        principalTable: "DevolucionesSatV2",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EventosDevolucionSat",
                schema: "dbo",
                columns: table => new
                {
                    DevolucionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Clave = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Operacion = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Huella = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Evidencia = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CodigoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Correlacion = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventosDevolucionSat", x => new { x.DevolucionId, x.Clave });
                    table.ForeignKey(
                        name: "FK_EventosDevolucionSat_CodigosDevolucionSat_CodigoId",
                        column: x => x.CodigoId,
                        principalSchema: "dbo",
                        principalTable: "CodigosDevolucionSat",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EventosDevolucionSat_DevolucionesSatV2_DevolucionId",
                        column: x => x.DevolucionId,
                        principalSchema: "dbo",
                        principalTable: "DevolucionesSatV2",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CodigosDevolucionSat_DevolucionId",
                schema: "dbo",
                table: "CodigosDevolucionSat",
                column: "DevolucionId",
                unique: true,
                filter: "[Vigente] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CodigosDevolucionSat_Referencia",
                schema: "dbo",
                table: "CodigosDevolucionSat",
                column: "Referencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DevolucionesSatV2_CobroRef",
                schema: "dbo",
                table: "DevolucionesSatV2",
                column: "CobroRef",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DevolucionesSatV2_ExpedienteId",
                schema: "dbo",
                table: "DevolucionesSatV2",
                column: "ExpedienteId");

            migrationBuilder.CreateIndex(
                name: "IX_DevolucionesSatV2_OrdenId_ExpedienteId",
                schema: "dbo",
                table: "DevolucionesSatV2",
                columns: new[] { "OrdenId", "ExpedienteId" });

            migrationBuilder.CreateIndex(
                name: "IX_DevolucionesSatV2_TipoCobro_CobroRef",
                schema: "dbo",
                table: "DevolucionesSatV2",
                columns: new[] { "TipoCobro", "CobroRef" });

            migrationBuilder.CreateIndex(
                name: "IX_EventosDevolucionSat_CodigoId",
                schema: "dbo",
                table: "EventosDevolucionSat",
                column: "CodigoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [dbo].[DevolucionesSatV2])
                    THROW 51070, 'Existen devoluciones SAT. Preserve su historial antes de revertir la migración.', 1;
                """);

            migrationBuilder.DropTable(
                name: "EventosDevolucionSat",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CodigosDevolucionSat",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "DevolucionesSatV2",
                schema: "dbo");
        }
    }
}
