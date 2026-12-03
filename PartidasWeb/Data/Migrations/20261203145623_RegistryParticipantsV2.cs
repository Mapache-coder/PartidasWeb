using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartidasWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class RegistryParticipantsV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<short>(
                name: "AnioHecho",
                schema: "dbo",
                table: "ActasRegistrales",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoSuspension",
                schema: "dbo",
                table: "ActasRegistrales",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Suspendida",
                schema: "dbo",
                table: "ActasRegistrales",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "PersonasRegistrales",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonasRegistrales", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ParticipantesRegistrales",
                schema: "dbo",
                columns: table => new
                {
                    ActaRegistralId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Posicion = table.Column<byte>(type: "tinyint", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    PersonaRegistralId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Rol = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    NombreHistorico = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Dni = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParticipantesRegistrales", x => new { x.ActaRegistralId, x.Posicion, x.Revision });
                    table.CheckConstraint("CK_Participante_Posicion", "[Posicion] IN (1, 2) AND [Revision] > 0");
                    table.ForeignKey(
                        name: "FK_ParticipantesRegistrales_ActasRegistrales_ActaRegistralId",
                        column: x => x.ActaRegistralId,
                        principalSchema: "dbo",
                        principalTable: "ActasRegistrales",
                        principalColumn: "ActaRegistralId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParticipantesRegistrales_PersonasRegistrales_PersonaRegistralId",
                        column: x => x.PersonaRegistralId,
                        principalSchema: "dbo",
                        principalTable: "PersonasRegistrales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActasRegistrales_TipoActa_AnioHecho",
                schema: "dbo",
                table: "ActasRegistrales",
                columns: new[] { "TipoActa", "AnioHecho" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Acta_AnioHecho",
                schema: "dbo",
                table: "ActasRegistrales",
                sql: "[AnioHecho] IS NULL OR [AnioHecho] BETWEEN 1 AND [Anio]");

            migrationBuilder.CreateIndex(
                name: "IX_ParticipantesRegistrales_Dni_ActaRegistralId",
                schema: "dbo",
                table: "ParticipantesRegistrales",
                columns: new[] { "Dni", "ActaRegistralId" });

            migrationBuilder.CreateIndex(
                name: "IX_ParticipantesRegistrales_PersonaRegistralId",
                schema: "dbo",
                table: "ParticipantesRegistrales",
                column: "PersonaRegistralId");

            migrationBuilder.Sql("""
                DECLARE @Participantes TABLE (
                    ActaId uniqueidentifier NOT NULL, PersonaId uniqueidentifier NOT NULL,
                    Posicion tinyint NOT NULL, Rol nvarchar(24) NOT NULL,
                    Nombre nvarchar(200) NOT NULL, Dni nvarchar(20) NULL
                );
                INSERT @Participantes (ActaId, PersonaId, Posicion, Rol, Nombre, Dni)
                SELECT ActaRegistralId, NEWID(), 1,
                    CASE TipoActa WHEN 'Matrimonio' THEN 'Contrayente' WHEN 'Defuncion' THEN 'Fallecido' ELSE 'Titular' END,
                    TitularPrincipal, DniTitularPrincipal
                FROM dbo.ActasRegistrales
                WHERE NULLIF(TRIM(TitularPrincipal), '') IS NOT NULL
                UNION ALL
                SELECT ActaRegistralId, NEWID(), 2,
                    CASE TipoActa WHEN 'Matrimonio' THEN 'Contrayente' ELSE 'Historico' END,
                    TitularSecundario, DniTitularSecundario
                FROM dbo.ActasRegistrales
                WHERE NULLIF(TRIM(TitularSecundario), '') IS NOT NULL;

                INSERT dbo.PersonasRegistrales (Id) SELECT PersonaId FROM @Participantes;
                INSERT dbo.ParticipantesRegistrales (ActaRegistralId, Posicion, Revision, PersonaRegistralId, Rol, NombreHistorico, Dni)
                SELECT ActaId, Posicion, 1, PersonaId, Rol, Nombre, Dni FROM @Participantes;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ParticipantesRegistrales",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PersonasRegistrales",
                schema: "dbo");

            migrationBuilder.DropIndex(
                name: "IX_ActasRegistrales_TipoActa_AnioHecho",
                schema: "dbo",
                table: "ActasRegistrales");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Acta_AnioHecho",
                schema: "dbo",
                table: "ActasRegistrales");

            migrationBuilder.DropColumn(
                name: "AnioHecho",
                schema: "dbo",
                table: "ActasRegistrales");

            migrationBuilder.DropColumn(
                name: "MotivoSuspension",
                schema: "dbo",
                table: "ActasRegistrales");

            migrationBuilder.DropColumn(
                name: "Suspendida",
                schema: "dbo",
                table: "ActasRegistrales");
        }
    }
}
