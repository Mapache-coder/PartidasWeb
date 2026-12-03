using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartidasWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class WorkflowNotificationsV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AvisosTramite",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HechoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DestinatarioId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreadoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LeidoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Correlacion = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AvisosTramite", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AvisosTramite_Expedientes_ExpedienteId",
                        column: x => x.ExpedienteId,
                        principalSchema: "dbo",
                        principalTable: "Expedientes",
                        principalColumn: "ExpedienteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HitosComunicacion",
                schema: "dbo",
                columns: table => new
                {
                    ExpedienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RegistradoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HitosComunicacion", x => new { x.ExpedienteId, x.Tipo });
                    table.ForeignKey(
                        name: "FK_HitosComunicacion_Expedientes_ExpedienteId",
                        column: x => x.ExpedienteId,
                        principalSchema: "dbo",
                        principalTable: "Expedientes",
                        principalColumn: "ExpedienteId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CorreosTramite",
                schema: "dbo",
                columns: table => new
                {
                    AvisoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Intentos = table.Column<int>(type: "int", nullable: false),
                    ProximoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Reserva = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReservaHastaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CorreosTramite", x => x.AvisoId);
                    table.CheckConstraint("CK_CorreoTramite_Intentos", "[Intentos] BETWEEN 0 AND 3");
                    table.CheckConstraint("CK_CorreoTramite_Reserva", "([Estado] = 'EnCurso' AND [Reserva] IS NOT NULL AND [ReservaHastaUtc] IS NOT NULL) OR ([Estado] IN ('Pendiente','Aceptado','FalloDefinitivo','InciertoDefinitivo','SinDestinatario') AND [Reserva] IS NULL AND [ReservaHastaUtc] IS NULL)");
                    table.ForeignKey(
                        name: "FK_CorreosTramite_AvisosTramite_AvisoId",
                        column: x => x.AvisoId,
                        principalSchema: "dbo",
                        principalTable: "AvisosTramite",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AvisosTramite_DestinatarioId_CreadoUtc",
                schema: "dbo",
                table: "AvisosTramite",
                columns: new[] { "DestinatarioId", "CreadoUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AvisosTramite_ExpedienteId",
                schema: "dbo",
                table: "AvisosTramite",
                column: "ExpedienteId");

            migrationBuilder.CreateIndex(
                name: "IX_AvisosTramite_Tipo_HechoId_DestinatarioId",
                schema: "dbo",
                table: "AvisosTramite",
                columns: new[] { "Tipo", "HechoId", "DestinatarioId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CorreosTramite_Estado_ProximoUtc",
                schema: "dbo",
                table: "CorreosTramite",
                columns: new[] { "Estado", "ProximoUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CorreosTramite_Estado_ReservaHastaUtc",
                schema: "dbo",
                table: "CorreosTramite",
                columns: new[] { "Estado", "ReservaHastaUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [dbo].[AvisosTramite]) OR EXISTS (SELECT 1 FROM [dbo].[HitosComunicacion])
                    THROW 51071, 'Existen comunicaciones. Preserve su historial antes de revertir la migración.', 1;
                """);

            migrationBuilder.DropTable(
                name: "CorreosTramite",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "HitosComunicacion",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "AvisosTramite",
                schema: "dbo");
        }
    }
}
