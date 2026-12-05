using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Analytics.Migrations
{
    /// <inheritdoc />
    public partial class TrimAnalyticsToReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "dim_date");

            migrationBuilder.DropTable(
                name: "fact_act_reference");

            migrationBuilder.DropTable(
                name: "fact_content_exception");

            migrationBuilder.DropTable(
                name: "fact_version_change");

            migrationBuilder.DropTable(
                name: "fact_version_diff");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "dim_date",
                columns: table => new
                {
                    day = table.Column<DateOnly>(type: "date", nullable: false),
                    month = table.Column<DateOnly>(type: "date", nullable: false),
                    week = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dim_date", x => x.day);
                });

            migrationBuilder.CreateTable(
                name: "fact_act_reference",
                columns: table => new
                {
                    reference_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    act_date = table.Column<DateOnly>(type: "date", nullable: true),
                    act_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    act_type = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    authority = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    check_id = table.Column<int>(type: "integer", nullable: false),
                    mention_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_act_reference", x => x.reference_id);
                    table.ForeignKey(
                        name: "FK_fact_act_reference_fact_check_check_id",
                        column: x => x.check_id,
                        principalTable: "fact_check",
                        principalColumn: "check_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fact_content_exception",
                columns: table => new
                {
                    exception_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    check_id = table.Column<int>(type: "integer", nullable: false),
                    scope = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    wording = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_content_exception", x => x.exception_id);
                    table.ForeignKey(
                        name: "FK_fact_content_exception_fact_check_check_id",
                        column: x => x.check_id,
                        principalTable: "fact_check",
                        principalColumn: "check_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fact_version_diff",
                columns: table => new
                {
                    diff_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    added_count = table.Column<int>(type: "integer", nullable: false),
                    changed_count = table.Column<int>(type: "integer", nullable: false),
                    compared_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    fixed_finding_count = table.Column<int>(type: "integer", nullable: false),
                    from_version_id = table.Column<int>(type: "integer", nullable: false),
                    project_id = table.Column<int>(type: "integer", nullable: false),
                    removed_count = table.Column<int>(type: "integer", nullable: false),
                    to_version_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_version_diff", x => x.diff_id);
                    table.ForeignKey(
                        name: "FK_fact_version_diff_dim_project_project_id",
                        column: x => x.project_id,
                        principalTable: "dim_project",
                        principalColumn: "project_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_fact_version_diff_dim_version_from_version_id",
                        column: x => x.from_version_id,
                        principalTable: "dim_version",
                        principalColumn: "version_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_fact_version_diff_dim_version_to_version_id",
                        column: x => x.to_version_id,
                        principalTable: "dim_version",
                        principalColumn: "version_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fact_version_change",
                columns: table => new
                {
                    change_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    change_type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    diff_id = table.Column<int>(type: "integer", nullable: false),
                    new_value = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    old_value = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    subject = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_version_change", x => x.change_id);
                    table.ForeignKey(
                        name: "FK_fact_version_change_fact_version_diff_diff_id",
                        column: x => x.diff_id,
                        principalTable: "fact_version_diff",
                        principalColumn: "diff_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_dim_date_month",
                table: "dim_date",
                column: "month");

            migrationBuilder.CreateIndex(
                name: "IX_fact_act_reference_check_id",
                table: "fact_act_reference",
                column: "check_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_content_exception_check_id",
                table: "fact_content_exception",
                column: "check_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_version_change_diff_id",
                table: "fact_version_change",
                column: "diff_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_version_diff_from_version_id",
                table: "fact_version_diff",
                column: "from_version_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_version_diff_project_id",
                table: "fact_version_diff",
                column: "project_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_version_diff_to_version_id",
                table: "fact_version_diff",
                column: "to_version_id");
        }
    }
}
