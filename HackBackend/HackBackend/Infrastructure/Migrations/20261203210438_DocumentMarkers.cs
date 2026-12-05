using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DocumentMarkers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DocumentMarkers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FileName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    PdfPageCount = table.Column<int>(type: "integer", nullable: false),
                    ReadingMethod = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    FileForm = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ActLevel = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    HeaderAuthority = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ActType = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    FirstPageSignature = table.Column<string>(type: "text", nullable: true),
                    InstructionFragment = table.Column<string>(type: "text", nullable: true),
                    CompilerFragment = table.Column<string>(type: "text", nullable: true),
                    DepartmentHeadMention = table.Column<string>(type: "text", nullable: true),
                    IdenticalFileHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    OpeningLines = table.Column<string>(type: "text", nullable: true),
                    HeaderCheckNote = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentMarkers", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentMarkers_ActLevel",
                table: "DocumentMarkers",
                column: "ActLevel");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentMarkers_ActType",
                table: "DocumentMarkers",
                column: "ActType");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentMarkers_FileName",
                table: "DocumentMarkers",
                column: "FileName");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentMarkers_HeaderAuthority",
                table: "DocumentMarkers",
                column: "HeaderAuthority");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentMarkers_IdenticalFileHash",
                table: "DocumentMarkers",
                column: "IdenticalFileHash");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DocumentMarkers");
        }
    }
}
