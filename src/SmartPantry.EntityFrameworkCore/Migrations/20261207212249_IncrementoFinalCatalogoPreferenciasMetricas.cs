using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPantry.Migrations
{
    /// <inheritdoc />
    public partial class IncrementoFinalCatalogoPreferenciasMetricas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Alergenos",
                table: "AppProductos",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Categorias",
                table: "AppProductos",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodigoBarras",
                table: "AppProductos",
                type: "nvarchar(14)",
                maxLength: 14,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaConsulta",
                table: "AppProductos",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FuenteDatos",
                table: "AppProductos",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImagenUrl",
                table: "AppProductos",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Ingredientes",
                table: "AppProductos",
                type: "nvarchar(max)",
                maxLength: 4096,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Marca",
                table: "AppProductos",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Nova",
                table: "AppProductos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NutriScore",
                table: "AppProductos",
                type: "nvarchar(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Nota",
                table: "AppDespensaItems",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AppPreferenciasAlimentarias",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Alergenos = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: true),
                    Ingredientes = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    MostrarAlertas = table.Column<bool>(type: "bit", nullable: false),
                    DiasUmbralVencimiento = table.Column<int>(type: "int", nullable: false),
                    ExtraProperties = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppPreferenciasAlimentarias", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppRegistrosLlamadasExternas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Resultado = table.Column<int>(type: "int", nullable: false),
                    DuracionMs = table.Column<int>(type: "int", nullable: false),
                    Operacion = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExtraProperties = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppRegistrosLlamadasExternas", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppProductos_CodigoBarras",
                table: "AppProductos",
                column: "CodigoBarras",
                unique: true,
                filter: "CodigoBarras IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AppPreferenciasAlimentarias_UsuarioId",
                table: "AppPreferenciasAlimentarias",
                column: "UsuarioId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppRegistrosLlamadasExternas_Fecha",
                table: "AppRegistrosLlamadasExternas",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_AppRegistrosLlamadasExternas_Tipo_Fecha",
                table: "AppRegistrosLlamadasExternas",
                columns: new[] { "Tipo", "Fecha" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppPreferenciasAlimentarias");

            migrationBuilder.DropTable(
                name: "AppRegistrosLlamadasExternas");

            migrationBuilder.DropIndex(
                name: "IX_AppProductos_CodigoBarras",
                table: "AppProductos");

            migrationBuilder.DropColumn(
                name: "Alergenos",
                table: "AppProductos");

            migrationBuilder.DropColumn(
                name: "Categorias",
                table: "AppProductos");

            migrationBuilder.DropColumn(
                name: "CodigoBarras",
                table: "AppProductos");

            migrationBuilder.DropColumn(
                name: "FechaConsulta",
                table: "AppProductos");

            migrationBuilder.DropColumn(
                name: "FuenteDatos",
                table: "AppProductos");

            migrationBuilder.DropColumn(
                name: "ImagenUrl",
                table: "AppProductos");

            migrationBuilder.DropColumn(
                name: "Ingredientes",
                table: "AppProductos");

            migrationBuilder.DropColumn(
                name: "Marca",
                table: "AppProductos");

            migrationBuilder.DropColumn(
                name: "Nova",
                table: "AppProductos");

            migrationBuilder.DropColumn(
                name: "NutriScore",
                table: "AppProductos");

            migrationBuilder.DropColumn(
                name: "Nota",
                table: "AppDespensaItems");
        }
    }
}
