using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartidasWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialAuditoriaDb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "Expedientes",
                schema: "dbo",
                columns: table => new
                {
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NumeroExpediente = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CiudadanoId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CorreoContacto = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    TipoActa = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    FechaCreacionUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaActualizacionUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Expedientes", x => x.ExpedienteId);
                });

            migrationBuilder.CreateTable(
                name: "ActasRegistrales",
                schema: "dbo",
                columns: table => new
                {
                    ActaRegistralId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TipoActa = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    NumeroActa = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Anio = table.Column<short>(type: "smallint", nullable: false),
                    TitularPrincipal = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TitularSecundario = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DniTitularPrincipal = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DniTitularSecundario = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DocumentoFuenteHash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    DocumentoFuenteRef = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    OcrEstado = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                    OcrConfianza = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: true),
                    OcrVersion = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    OcrValidadoPor = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    OcrValidadoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FechaRegistroUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActasRegistrales", x => x.ActaRegistralId);
                    table.ForeignKey(
                        name: "FK_ActasRegistrales_Expedientes_ExpedienteId",
                        column: x => x.ExpedienteId,
                        principalSchema: "dbo",
                        principalTable: "Expedientes",
                        principalColumn: "ExpedienteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AuditoriaLogs",
                schema: "dbo",
                columns: table => new
                {
                    AuditoriaLogId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CorrelationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Operacion = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Recurso = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Resultado = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    CodigoError = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    DetalleHash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: true),
                    FechaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditoriaLogs", x => x.AuditoriaLogId);
                    table.ForeignKey(
                        name: "FK_AuditoriaLogs_Expedientes_ExpedienteId",
                        column: x => x.ExpedienteId,
                        principalSchema: "dbo",
                        principalTable: "Expedientes",
                        principalColumn: "ExpedienteId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "PagosSat",
                schema: "dbo",
                columns: table => new
                {
                    PagoSatId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OrdenSatRef = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Moneda = table.Column<string>(type: "nchar(3)", fixedLength: true, maxLength: 3, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    CodigoRespuesta = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    FechaOperacionUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaConciliacionUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RespuestaHash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagosSat", x => x.PagoSatId);
                    table.ForeignKey(
                        name: "FK_PagosSat_Expedientes_ExpedienteId",
                        column: x => x.ExpedienteId,
                        principalSchema: "dbo",
                        principalTable: "Expedientes",
                        principalColumn: "ExpedienteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActasRegistrales_DniTitularPrincipal_DniTitularSecundario",
                schema: "dbo",
                table: "ActasRegistrales",
                columns: new[] { "DniTitularPrincipal", "DniTitularSecundario" });

            migrationBuilder.CreateIndex(
                name: "IX_ActasRegistrales_ExpedienteId",
                schema: "dbo",
                table: "ActasRegistrales",
                column: "ExpedienteId");

            migrationBuilder.CreateIndex(
                name: "UX_ActasRegistrales_Tipo_Numero_Anio",
                schema: "dbo",
                table: "ActasRegistrales",
                columns: new[] { "TipoActa", "NumeroActa", "Anio" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditoriaLogs_CorrelationId",
                schema: "dbo",
                table: "AuditoriaLogs",
                column: "CorrelationId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditoriaLogs_ExpedienteId_FechaUtc",
                schema: "dbo",
                table: "AuditoriaLogs",
                columns: new[] { "ExpedienteId", "FechaUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Expedientes_NumeroExpediente",
                schema: "dbo",
                table: "Expedientes",
                column: "NumeroExpediente",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PagosSat_ExpedienteId_OrdenSatRef",
                schema: "dbo",
                table: "PagosSat",
                columns: new[] { "ExpedienteId", "OrdenSatRef" });

            migrationBuilder.CreateIndex(
                name: "IX_PagosSat_IdempotencyKey",
                schema: "dbo",
                table: "PagosSat",
                column: "IdempotencyKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActasRegistrales",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "AuditoriaLogs",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PagosSat",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Expedientes",
                schema: "dbo");
        }
    }
}
