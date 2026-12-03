using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartidasWeb.Data.IdentityMigrations
{
    /// <inheritdoc />
    public partial class MunicipalStaffV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ActivacionMunicipalPendiente",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "MunicipalDeshabilitado",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "PersonalMunicipalGestionado",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [dbo].[AspNetUsers] WHERE [PersonalMunicipalGestionado] = 1 OR
                    [MunicipalDeshabilitado] = 1 OR [ActivacionMunicipalPendiente] = 1)
                    THROW 51075, 'Existen cuentas municipales gestionadas. Preserve su estado antes de revertir.', 1;
                """);

            migrationBuilder.DropColumn(
                name: "ActivacionMunicipalPendiente",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "MunicipalDeshabilitado",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "PersonalMunicipalGestionado",
                table: "AspNetUsers");
        }
    }
}
