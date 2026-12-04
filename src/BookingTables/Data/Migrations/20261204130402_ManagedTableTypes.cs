using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BookingTables.Data.Migrations
{
    /// <inheritdoc />
    public partial class ManagedTableTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Type",
                table: "GamingTables",
                newName: "TableTypeId");

            migrationBuilder.RenameColumn(
                name: "RequiredTableType",
                table: "Games",
                newName: "TableTypeId");

            migrationBuilder.CreateTable(
                name: "TableTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TableTypes", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "TableTypes",
                columns: new[] { "Id", "Description", "IsActive", "Name" },
                values: new object[,]
                {
                    { 1, "standing", true, "High" },
                    { 2, "seated", true, "Low" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_GamingTables_TableTypeId",
                table: "GamingTables",
                column: "TableTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Games_TableTypeId",
                table: "Games",
                column: "TableTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_TableTypes_Name",
                table: "TableTypes",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Games_TableTypes_TableTypeId",
                table: "Games",
                column: "TableTypeId",
                principalTable: "TableTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_GamingTables_TableTypes_TableTypeId",
                table: "GamingTables",
                column: "TableTypeId",
                principalTable: "TableTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Games_TableTypes_TableTypeId",
                table: "Games");

            migrationBuilder.DropForeignKey(
                name: "FK_GamingTables_TableTypes_TableTypeId",
                table: "GamingTables");

            migrationBuilder.DropTable(
                name: "TableTypes");

            migrationBuilder.DropIndex(
                name: "IX_GamingTables_TableTypeId",
                table: "GamingTables");

            migrationBuilder.DropIndex(
                name: "IX_Games_TableTypeId",
                table: "Games");

            migrationBuilder.RenameColumn(
                name: "TableTypeId",
                table: "GamingTables",
                newName: "Type");

            migrationBuilder.RenameColumn(
                name: "TableTypeId",
                table: "Games",
                newName: "RequiredTableType");
        }
    }
}
