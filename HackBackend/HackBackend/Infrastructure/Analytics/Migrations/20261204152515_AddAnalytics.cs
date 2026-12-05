using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Analytics.Migrations
{
    /// <inheritdoc />
    public partial class AddAnalytics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "dim_date",
                columns: table => new
                {
                    day = table.Column<DateOnly>(type: "date", nullable: false),
                    week = table.Column<DateOnly>(type: "date", nullable: false),
                    month = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dim_date", x => x.day);
                });

            migrationBuilder.CreateTable(
                name: "dim_project",
                columns: table => new
                {
                    project_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    owner_user_id = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    opened_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dim_project", x => x.project_id);
                });

            migrationBuilder.CreateTable(
                name: "dim_version",
                columns: table => new
                {
                    version_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<int>(type: "integer", nullable: false),
                    source_document_id = table.Column<int>(type: "integer", nullable: false),
                    version_no = table.Column<int>(type: "integer", nullable: false),
                    file_name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    file_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dim_version", x => x.version_id);
                    table.ForeignKey(
                        name: "FK_dim_version_dim_project_project_id",
                        column: x => x.project_id,
                        principalTable: "dim_project",
                        principalColumn: "project_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fact_check",
                columns: table => new
                {
                    check_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    version_id = table.Column<int>(type: "integer", nullable: false),
                    checked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    checker = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    model_status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    finding_count = table.Column<int>(type: "integer", nullable: false),
                    critical_count = table.Column<int>(type: "integer", nullable: false),
                    has_finding = table.Column<bool>(type: "boolean", nullable: false),
                    has_critical = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_check", x => x.check_id);
                    table.ForeignKey(
                        name: "FK_fact_check_dim_version_version_id",
                        column: x => x.version_id,
                        principalTable: "dim_version",
                        principalColumn: "version_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fact_decision",
                columns: table => new
                {
                    decision_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<int>(type: "integer", nullable: false),
                    version_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    route_role_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    decided_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    decision = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_decision", x => x.decision_id);
                    table.ForeignKey(
                        name: "FK_fact_decision_dim_project_project_id",
                        column: x => x.project_id,
                        principalTable: "dim_project",
                        principalColumn: "project_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_fact_decision_dim_version_version_id",
                        column: x => x.version_id,
                        principalTable: "dim_version",
                        principalColumn: "version_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fact_version_diff",
                columns: table => new
                {
                    diff_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    project_id = table.Column<int>(type: "integer", nullable: false),
                    from_version_id = table.Column<int>(type: "integer", nullable: false),
                    to_version_id = table.Column<int>(type: "integer", nullable: false),
                    compared_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    added_count = table.Column<int>(type: "integer", nullable: false),
                    removed_count = table.Column<int>(type: "integer", nullable: false),
                    changed_count = table.Column<int>(type: "integer", nullable: false),
                    fixed_finding_count = table.Column<int>(type: "integer", nullable: false)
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
                name: "fact_extraction",
                columns: table => new
                {
                    check_id = table.Column<int>(type: "integer", nullable: false),
                    act_type = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    effective_text = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    effective_on = table.Column<DateOnly>(type: "date", nullable: true),
                    has_fio = table.Column<bool>(type: "boolean", nullable: false),
                    has_position = table.Column<bool>(type: "boolean", nullable: false),
                    has_signature = table.Column<bool>(type: "boolean", nullable: false),
                    has_date = table.Column<bool>(type: "boolean", nullable: false),
                    has_number = table.Column<bool>(type: "boolean", nullable: false),
                    has_place = table.Column<bool>(type: "boolean", nullable: false),
                    has_basis = table.Column<bool>(type: "boolean", nullable: false),
                    read_status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_extraction", x => x.check_id);
                    table.ForeignKey(
                        name: "FK_fact_extraction_fact_check_check_id",
                        column: x => x.check_id,
                        principalTable: "fact_check",
                        principalColumn: "check_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fact_finding",
                columns: table => new
                {
                    finding_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    check_id = table.Column<int>(type: "integer", nullable: false),
                    code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    severity = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    source = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_finding", x => x.finding_id);
                    table.ForeignKey(
                        name: "FK_fact_finding_fact_check_check_id",
                        column: x => x.check_id,
                        principalTable: "fact_check",
                        principalColumn: "check_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fact_version_change",
                columns: table => new
                {
                    change_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    diff_id = table.Column<int>(type: "integer", nullable: false),
                    change_type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    subject = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    old_value = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    new_value = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true)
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
                name: "IX_dim_project_opened_at",
                table: "dim_project",
                column: "opened_at");

            migrationBuilder.CreateIndex(
                name: "IX_dim_version_project_id_version_no",
                table: "dim_version",
                columns: new[] { "project_id", "version_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_fact_check_checked_at",
                table: "fact_check",
                column: "checked_at");

            migrationBuilder.CreateIndex(
                name: "IX_fact_check_version_id",
                table: "fact_check",
                column: "version_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_decision_decided_at",
                table: "fact_decision",
                column: "decided_at");

            migrationBuilder.CreateIndex(
                name: "IX_fact_decision_project_id",
                table: "fact_decision",
                column: "project_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_decision_version_id",
                table: "fact_decision",
                column: "version_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_finding_check_id",
                table: "fact_finding",
                column: "check_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_finding_code",
                table: "fact_finding",
                column: "code");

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "dim_date");

            migrationBuilder.DropTable(
                name: "fact_decision");

            migrationBuilder.DropTable(
                name: "fact_extraction");

            migrationBuilder.DropTable(
                name: "fact_finding");

            migrationBuilder.DropTable(
                name: "fact_version_change");

            migrationBuilder.DropTable(
                name: "fact_check");

            migrationBuilder.DropTable(
                name: "fact_version_diff");

            migrationBuilder.DropTable(
                name: "dim_version");

            migrationBuilder.DropTable(
                name: "dim_project");
        }
    }
}
