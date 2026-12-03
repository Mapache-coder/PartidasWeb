using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartidasWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class FunctionalClosureAttentionV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EvaluacionesImposibilidadEmision",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RevisionAtencion = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProponenteId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Motivo = table.Column<int>(type: "int", nullable: false),
                    Evidencia = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    PropuestaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    EvaluadorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    JustificacionDecision = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DecisionUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvaluacionesImposibilidadEmision", x => x.Id);
                    table.CheckConstraint("CK_ImposibilidadEmision_Motivo", "[Motivo] IN (1,2,3,4)");
                    table.ForeignKey(
                        name: "FK_EvaluacionesImposibilidadEmision_SolicitudesCiudadanas_ExpedienteId",
                        column: x => x.ExpedienteId,
                        principalSchema: "dbo",
                        principalTable: "SolicitudesCiudadanas",
                        principalColumn: "ExpedienteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesImposibilidadEmision_ExpedienteId",
                schema: "dbo",
                table: "EvaluacionesImposibilidadEmision",
                column: "ExpedienteId",
                unique: true,
                filter: "[Estado] IN (0,1)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EvaluacionesImposibilidadEmision",
                schema: "dbo");
        }
    }
}
