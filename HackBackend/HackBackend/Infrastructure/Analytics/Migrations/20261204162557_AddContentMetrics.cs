using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Analytics.Migrations
{
    /// <inheritdoc />
    public partial class AddContentMetrics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "has_cofinancing",
                table: "fact_extraction",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "repeal_kind",
                table: "fact_extraction",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "none");

            migrationBuilder.AddColumn<string>(
                name: "signature_status",
                table: "fact_extraction",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "signer_name",
                table: "fact_extraction",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "signer_position",
                table: "fact_extraction",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "fact_act_reference",
                columns: table => new
                {
                    reference_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    check_id = table.Column<int>(type: "integer", nullable: false),
                    act_type = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    authority = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    act_date = table.Column<DateOnly>(type: "date", nullable: true),
                    act_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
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
                name: "fact_addressee",
                columns: table => new
                {
                    addressee_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    check_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    audience = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    is_group = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_addressee", x => x.addressee_id);
                    table.ForeignKey(
                        name: "FK_fact_addressee_fact_check_check_id",
                        column: x => x.check_id,
                        principalTable: "fact_check",
                        principalColumn: "check_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fact_amount",
                columns: table => new
                {
                    amount_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    check_id = table.Column<int>(type: "integer", nullable: false),
                    value = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    purpose = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_amount", x => x.amount_id);
                    table.ForeignKey(
                        name: "FK_fact_amount_fact_check_check_id",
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
                name: "fact_funding_source",
                columns: table => new
                {
                    funding_source_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    check_id = table.Column<int>(type: "integer", nullable: false),
                    source = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    share = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_funding_source", x => x.funding_source_id);
                    table.ForeignKey(
                        name: "FK_fact_funding_source_fact_check_check_id",
                        column: x => x.check_id,
                        principalTable: "fact_check",
                        principalColumn: "check_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fact_operative_item",
                columns: table => new
                {
                    operative_item_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    check_id = table.Column<int>(type: "integer", nullable: false),
                    kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    text = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_operative_item", x => x.operative_item_id);
                    table.ForeignKey(
                        name: "FK_fact_operative_item_fact_check_check_id",
                        column: x => x.check_id,
                        principalTable: "fact_check",
                        principalColumn: "check_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fact_topic",
                columns: table => new
                {
                    topic_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    check_id = table.Column<int>(type: "integer", nullable: false),
                    label = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    is_primary = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_topic", x => x.topic_id);
                    table.ForeignKey(
                        name: "FK_fact_topic_fact_check_check_id",
                        column: x => x.check_id,
                        principalTable: "fact_check",
                        principalColumn: "check_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_fact_act_reference_check_id",
                table: "fact_act_reference",
                column: "check_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_addressee_audience",
                table: "fact_addressee",
                column: "audience");

            migrationBuilder.CreateIndex(
                name: "IX_fact_addressee_check_id",
                table: "fact_addressee",
                column: "check_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_amount_check_id",
                table: "fact_amount",
                column: "check_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_content_exception_check_id",
                table: "fact_content_exception",
                column: "check_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_funding_source_check_id",
                table: "fact_funding_source",
                column: "check_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_operative_item_check_id",
                table: "fact_operative_item",
                column: "check_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_operative_item_kind",
                table: "fact_operative_item",
                column: "kind");

            migrationBuilder.CreateIndex(
                name: "IX_fact_topic_label",
                table: "fact_topic",
                column: "label");

            migrationBuilder.CreateIndex(
                name: "IX_fact_topic_one_primary",
                table: "fact_topic",
                column: "check_id",
                unique: true,
                filter: "is_primary");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "fact_act_reference");

            migrationBuilder.DropTable(
                name: "fact_addressee");

            migrationBuilder.DropTable(
                name: "fact_amount");

            migrationBuilder.DropTable(
                name: "fact_content_exception");

            migrationBuilder.DropTable(
                name: "fact_funding_source");

            migrationBuilder.DropTable(
                name: "fact_operative_item");

            migrationBuilder.DropTable(
                name: "fact_topic");

            migrationBuilder.DropColumn(
                name: "has_cofinancing",
                table: "fact_extraction");

            migrationBuilder.DropColumn(
                name: "repeal_kind",
                table: "fact_extraction");

            migrationBuilder.DropColumn(
                name: "signature_status",
                table: "fact_extraction");

            migrationBuilder.DropColumn(
                name: "signer_name",
                table: "fact_extraction");

            migrationBuilder.DropColumn(
                name: "signer_position",
                table: "fact_extraction");
        }
    }
}
