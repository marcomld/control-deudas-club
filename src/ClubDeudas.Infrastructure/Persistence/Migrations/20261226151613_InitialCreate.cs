using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClubDeudas.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Clientes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    NombreCompleto = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Telefono = table.Column<string>(type: "TEXT", maxLength: 25, nullable: true),
                    Notas = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Activo = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clientes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConfiguracionesSistema",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false),
                    NombreClub = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    DiasUmbralMora = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 7),
                    MonedaSimbolo = table.Column<string>(type: "TEXT", maxLength: 5, nullable: false, defaultValue: "$")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionesSistema", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LogsAuditoria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Entidad = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    EntidadId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Accion = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    DetalleJson = table.Column<string>(type: "TEXT", nullable: false),
                    FechaUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LogsAuditoria", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Abonos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ClienteId = table.Column<Guid>(type: "TEXT", nullable: false),
                    FechaAbono = table.Column<DateTime>(type: "TEXT", nullable: false),
                    MontoTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MetodoPago = table.Column<int>(type: "INTEGER", nullable: false),
                    ModoAplicacion = table.Column<int>(type: "INTEGER", nullable: false),
                    Nota = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Anulado = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    MotivoAnulacion = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Abonos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Abonos_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Consumos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ClienteId = table.Column<Guid>(type: "TEXT", nullable: false),
                    FechaConsumo = table.Column<DateTime>(type: "TEXT", nullable: false),
                    MontoTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPendiente = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<int>(type: "INTEGER", nullable: false),
                    Nota = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Anulado = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    MotivoAnulacion = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Consumos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Consumos_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AplicacionesAbono",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    AbonoId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ConsumoId = table.Column<Guid>(type: "TEXT", nullable: false),
                    MontoAplicado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaAplicacion = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AplicacionesAbono", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AplicacionesAbono_Abonos_AbonoId",
                        column: x => x.AbonoId,
                        principalTable: "Abonos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionesAbono_Consumos_ConsumoId",
                        column: x => x.ConsumoId,
                        principalTable: "Consumos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "ConfiguracionesSistema",
                columns: new[] { "Id", "DiasUmbralMora", "MonedaSimbolo", "NombreClub" },
                values: new object[] { 1, 7, "$", "Club de Nutrición" });

            migrationBuilder.CreateIndex(
                name: "IX_Abonos_ClienteId",
                table: "Abonos",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_Abonos_ClienteId_Anulado_FechaAbono",
                table: "Abonos",
                columns: new[] { "ClienteId", "Anulado", "FechaAbono" });

            migrationBuilder.CreateIndex(
                name: "IX_Abonos_FechaAbono",
                table: "Abonos",
                column: "FechaAbono");

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesAbono_AbonoId",
                table: "AplicacionesAbono",
                column: "AbonoId");

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesAbono_ConsumoId",
                table: "AplicacionesAbono",
                column: "ConsumoId");

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesAbono_FechaAplicacion",
                table: "AplicacionesAbono",
                column: "FechaAplicacion");

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_Activo",
                table: "Clientes",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_NombreCompleto",
                table: "Clientes",
                column: "NombreCompleto");

            migrationBuilder.CreateIndex(
                name: "IX_Consumos_ClienteId",
                table: "Consumos",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_Consumos_ClienteId_Anulado_FechaConsumo",
                table: "Consumos",
                columns: new[] { "ClienteId", "Anulado", "FechaConsumo" });

            migrationBuilder.CreateIndex(
                name: "IX_Consumos_FechaConsumo",
                table: "Consumos",
                column: "FechaConsumo");

            migrationBuilder.CreateIndex(
                name: "IX_LogsAuditoria_Entidad_EntidadId",
                table: "LogsAuditoria",
                columns: new[] { "Entidad", "EntidadId" });

            migrationBuilder.CreateIndex(
                name: "IX_LogsAuditoria_FechaUtc",
                table: "LogsAuditoria",
                column: "FechaUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AplicacionesAbono");

            migrationBuilder.DropTable(
                name: "ConfiguracionesSistema");

            migrationBuilder.DropTable(
                name: "LogsAuditoria");

            migrationBuilder.DropTable(
                name: "Abonos");

            migrationBuilder.DropTable(
                name: "Consumos");

            migrationBuilder.DropTable(
                name: "Clientes");
        }
    }
}
