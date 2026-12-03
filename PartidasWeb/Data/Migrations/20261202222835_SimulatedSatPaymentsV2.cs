using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartidasWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class SimulatedSatPaymentsV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OrdenesSatV2",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaveEmision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Referencia = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    EmitidaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    VenceUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Vigente = table.Column<bool>(type: "bit", nullable: false),
                    AusenciaAcreditada = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrdenesSatV2", x => x.Id);
                    table.UniqueConstraint("AK_OrdenesSatV2_Id_ExpedienteId", x => new { x.Id, x.ExpedienteId });
                    table.CheckConstraint("CK_OrdenSatV2_Tarifa", "[Importe] = 13.40 AND [Moneda] = 'PEN'");
                    table.CheckConstraint("CK_OrdenSatV2_Vigente", "([Estado] = 'Anulada' AND [Vigente] = 0) OR ([Estado] <> 'Anulada' AND [Vigente] = 1)");
                    table.ForeignKey(
                        name: "FK_OrdenesSatV2_SolicitudesCiudadanas_ExpedienteId",
                        column: x => x.ExpedienteId,
                        principalSchema: "dbo",
                        principalTable: "SolicitudesCiudadanas",
                        principalColumn: "ExpedienteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CobrosSatV2",
                schema: "dbo",
                columns: table => new
                {
                    OrdenId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Referencia = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Correlacion = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CobrosSatV2", x => x.OrdenId);
                    table.ForeignKey(
                        name: "FK_CobrosSatV2_OrdenesSatV2_OrdenId_ExpedienteId",
                        columns: x => new { x.OrdenId, x.ExpedienteId },
                        principalSchema: "dbo",
                        principalTable: "OrdenesSatV2",
                        principalColumns: new[] { "Id", "ExpedienteId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EventosSatV2",
                schema: "dbo",
                columns: table => new
                {
                    OrdenId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Clave = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Accion = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Resultado = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: false),
                    FechaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Correlacion = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventosSatV2", x => new { x.OrdenId, x.Clave });
                    table.ForeignKey(
                        name: "FK_EventosSatV2_OrdenesSatV2_OrdenId",
                        column: x => x.OrdenId,
                        principalSchema: "dbo",
                        principalTable: "OrdenesSatV2",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CobrosSatV2_ExpedienteId",
                schema: "dbo",
                table: "CobrosSatV2",
                column: "ExpedienteId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CobrosSatV2_OrdenId_ExpedienteId",
                schema: "dbo",
                table: "CobrosSatV2",
                columns: new[] { "OrdenId", "ExpedienteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CobrosSatV2_Referencia",
                schema: "dbo",
                table: "CobrosSatV2",
                column: "Referencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesSatV2_ExpedienteId",
                schema: "dbo",
                table: "OrdenesSatV2",
                column: "ExpedienteId",
                unique: true,
                filter: "[Vigente] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesSatV2_ExpedienteId_ClaveEmision",
                schema: "dbo",
                table: "OrdenesSatV2",
                columns: new[] { "ExpedienteId", "ClaveEmision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesSatV2_Referencia",
                schema: "dbo",
                table: "OrdenesSatV2",
                column: "Referencia",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM dbo.OrdenesSatV2)
                    THROW 51067, 'La reversión eliminaría órdenes, cobros o evidencias del SAT simulado.', 1;
                """);

            migrationBuilder.DropTable(
                name: "CobrosSatV2",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "EventosSatV2",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "OrdenesSatV2",
                schema: "dbo");
        }
    }
}
