using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartidasWeb.Data.Migrations
{
    /// <inheritdoc />
    public partial class RegistryCatalogV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (
                    SELECT 1 FROM dbo.ActasRegistrales
                    GROUP BY TipoActa, UPPER(LTRIM(RTRIM(NumeroActa))), Anio
                    HAVING COUNT_BIG(*) > 1
                )
                    THROW 51060, 'Hay colisiones en la clave registral normalizada. Se requiere revisión autorizada.', 1;
                """);

            migrationBuilder.DropIndex(
                name: "UX_ActasRegistrales_Tipo_Numero_Anio",
                schema: "dbo",
                table: "ActasRegistrales");

            migrationBuilder.AddColumn<Guid>(
                name: "ActaRegistralId",
                schema: "dbo",
                table: "Expedientes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "ExpedienteId",
                schema: "dbo",
                table: "ActasRegistrales",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentoFuenteRef",
                schema: "dbo",
                table: "ActasRegistrales",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(300)",
                oldMaxLength: 300);

            migrationBuilder.AlterColumn<string>(
                name: "DocumentoFuenteHash",
                schema: "dbo",
                table: "ActasRegistrales",
                type: "nchar(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nchar(64)",
                oldFixedLength: true,
                oldMaxLength: 64);

            migrationBuilder.AddColumn<bool>(
                name: "VisibleEnConsulta",
                schema: "dbo",
                table: "ActasRegistrales",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "NumeroActaNormalizado",
                schema: "dbo",
                table: "ActasRegistrales",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true,
                computedColumnSql: "UPPER(LTRIM(RTRIM([NumeroActa])))",
                stored: true);

            migrationBuilder.CreateTable(
                name: "OriginalesDigitales",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActaRegistralId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Referencia = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Hash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    Bytes = table.Column<long>(type: "bigint", nullable: false),
                    Origen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CargadoPor = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CargadoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    VerificadoPor = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    VerificadoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Apto = table.Column<bool>(type: "bit", nullable: true),
                    Vigente = table.Column<bool>(type: "bit", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OriginalesDigitales", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OriginalesDigitales_ActasRegistrales_ActaRegistralId",
                        column: x => x.ActaRegistralId,
                        principalSchema: "dbo",
                        principalTable: "ActasRegistrales",
                        principalColumn: "ActaRegistralId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Expedientes_ActaRegistralId",
                schema: "dbo",
                table: "Expedientes",
                column: "ActaRegistralId");

            migrationBuilder.CreateIndex(
                name: "UX_ActasRegistrales_Tipo_Numero_Anio",
                schema: "dbo",
                table: "ActasRegistrales",
                columns: new[] { "TipoActa", "NumeroActaNormalizado", "Anio" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OriginalesDigitales_ActaRegistralId",
                schema: "dbo",
                table: "OriginalesDigitales",
                column: "ActaRegistralId",
                unique: true,
                filter: "[Vigente] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_OriginalesDigitales_ActaRegistralId_Version",
                schema: "dbo",
                table: "OriginalesDigitales",
                columns: new[] { "ActaRegistralId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OriginalesDigitales_Referencia",
                schema: "dbo",
                table: "OriginalesDigitales",
                column: "Referencia",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Expedientes_ActasRegistrales_ActaRegistralId",
                schema: "dbo",
                table: "Expedientes",
                column: "ActaRegistralId",
                principalSchema: "dbo",
                principalTable: "ActasRegistrales",
                principalColumn: "ActaRegistralId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM dbo.OriginalesDigitales)
                   OR EXISTS (SELECT 1 FROM dbo.Expedientes WHERE ActaRegistralId IS NOT NULL)
                   OR EXISTS (SELECT 1 FROM dbo.ActasRegistrales WHERE ExpedienteId IS NULL
                       OR DocumentoFuenteRef IS NULL OR DocumentoFuenteHash IS NULL OR VisibleEnConsulta = 1)
                    THROW 51061, 'El catálogo V2 contiene datos que requieren recuperación o conciliación antes de revertir.', 1;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Expedientes_ActasRegistrales_ActaRegistralId",
                schema: "dbo",
                table: "Expedientes");

            migrationBuilder.DropTable(
                name: "OriginalesDigitales",
                schema: "dbo");

            migrationBuilder.DropIndex(
                name: "IX_Expedientes_ActaRegistralId",
                schema: "dbo",
                table: "Expedientes");

            migrationBuilder.DropIndex(
                name: "UX_ActasRegistrales_Tipo_Numero_Anio",
                schema: "dbo",
                table: "ActasRegistrales");

            migrationBuilder.DropColumn(
                name: "NumeroActaNormalizado",
                schema: "dbo",
                table: "ActasRegistrales");

            migrationBuilder.DropColumn(
                name: "ActaRegistralId",
                schema: "dbo",
                table: "Expedientes");

            migrationBuilder.DropColumn(
                name: "VisibleEnConsulta",
                schema: "dbo",
                table: "ActasRegistrales");

            migrationBuilder.AlterColumn<Guid>(
                name: "ExpedienteId",
                schema: "dbo",
                table: "ActasRegistrales",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DocumentoFuenteRef",
                schema: "dbo",
                table: "ActasRegistrales",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(300)",
                oldMaxLength: 300,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DocumentoFuenteHash",
                schema: "dbo",
                table: "ActasRegistrales",
                type: "nchar(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nchar(64)",
                oldFixedLength: true,
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_ActasRegistrales_Tipo_Numero_Anio",
                schema: "dbo",
                table: "ActasRegistrales",
                columns: new[] { "TipoActa", "NumeroActa", "Anio" },
                unique: true);
        }
    }
}
