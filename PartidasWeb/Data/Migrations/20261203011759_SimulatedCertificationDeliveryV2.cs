using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartidasWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class SimulatedCertificationDeliveryV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EmisionesSimuladas",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RevisionPreparacion = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RevisionOriginal = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirmanteId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaveAprobacion = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CorrelacionAprobacion = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AprobadaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ArchivoRef = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    HashFinal = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    Bytes = table.Column<long>(type: "bigint", nullable: true),
                    CodigoPublico = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    Modo = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    PublicadaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmisionesSimuladas", x => x.Id);
                    table.CheckConstraint("CK_Emision_Archivo", "[Estado] NOT IN ('ArchivoVerificado', 'Publicada') OR ([ArchivoRef] IS NOT NULL AND [HashFinal] IS NOT NULL AND [Bytes] IS NOT NULL AND [Bytes] > 0)");
                    table.CheckConstraint("CK_Emision_Modo", "[Modo] = 'SIMULADO'");
                    table.CheckConstraint("CK_Emision_Publicada", "[Estado] <> 'Publicada' OR ([PublicadaUtc] IS NOT NULL AND [AprobadaUtc] IS NOT NULL AND [ClaveAprobacion] IS NOT NULL AND [CorrelacionAprobacion] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_EmisionesSimuladas_AtencionesPagadas_ExpedienteId",
                        column: x => x.ExpedienteId,
                        principalSchema: "dbo",
                        principalTable: "AtencionesPagadas",
                        principalColumn: "ExpedienteId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmisionesSimuladas_OriginalesDigitales_OriginalId",
                        column: x => x.OriginalId,
                        principalSchema: "dbo",
                        principalTable: "OriginalesDigitales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmisionesSimuladas_ArchivoRef",
                schema: "dbo",
                table: "EmisionesSimuladas",
                column: "ArchivoRef",
                unique: true,
                filter: "[ArchivoRef] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EmisionesSimuladas_CodigoPublico",
                schema: "dbo",
                table: "EmisionesSimuladas",
                column: "CodigoPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmisionesSimuladas_ExpedienteId",
                schema: "dbo",
                table: "EmisionesSimuladas",
                column: "ExpedienteId",
                unique: true,
                filter: "[Estado] = 'Publicada'");

            migrationBuilder.CreateIndex(
                name: "IX_EmisionesSimuladas_ExpedienteId_RevisionPreparacion",
                schema: "dbo",
                table: "EmisionesSimuladas",
                columns: new[] { "ExpedienteId", "RevisionPreparacion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmisionesSimuladas_FirmanteId_ClaveAprobacion",
                schema: "dbo",
                table: "EmisionesSimuladas",
                columns: new[] { "FirmanteId", "ClaveAprobacion" },
                unique: true,
                filter: "[ClaveAprobacion] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EmisionesSimuladas_OriginalId",
                schema: "dbo",
                table: "EmisionesSimuladas",
                column: "OriginalId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [dbo].[EmisionesSimuladas])
                    THROW 51069, 'Existen emisiones simuladas. Preserve sus registros antes de revertir la migración.', 1;
                """);

            migrationBuilder.DropTable(
                name: "EmisionesSimuladas",
                schema: "dbo");
        }
    }
}
