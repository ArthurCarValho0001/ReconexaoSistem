using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Reconexao.Api.Migrations
{
    /// <inheritdoc />
    public partial class ThreeFmMethodology : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PointAward_Source",
                table: "PointAwards");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GoogleActivity_Kind",
                table: "GoogleActivityDefinition");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GoogleCompletion_Kind",
                table: "GoogleActivityCompletion");

            migrationBuilder.CreateTable(
                name: "ThreeFmDraft",
                columns: table => new
                {
                    RegistrationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Definition = table.Column<string>(type: "text", nullable: false),
                    DefinitionHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UpdatedBy = table.Column<string>(type: "text", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThreeFmDraft", x => x.RegistrationId);
                    table.ForeignKey(
                        name: "FK_ThreeFmDraft_AspNetUsers_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ThreeFmDraft_GoogleFormRegistration_RegistrationId",
                        column: x => x.RegistrationId,
                        principalTable: "GoogleFormRegistration",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ThreeFmVersion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RegistrationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Definition = table.Column<string>(type: "text", nullable: false),
                    DefinitionHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    FormSnapshotHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Synthetic = table.Column<bool>(type: "boolean", nullable: false),
                    PublishedBy = table.Column<string>(type: "text", nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThreeFmVersion", x => x.Id);
                    table.CheckConstraint("CK_ThreeFmVersion_Number", "\"Number\" > 0");
                    table.ForeignKey(
                        name: "FK_ThreeFmVersion_AspNetUsers_PublishedBy",
                        column: x => x.PublishedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ThreeFmVersion_GoogleFormRegistration_RegistrationId",
                        column: x => x.RegistrationId,
                        principalTable: "GoogleFormRegistration",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ThreeFmResult",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CompletionId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    ActivityId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RegistrationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RevisionId = table.Column<long>(type: "bigint", nullable: false),
                    VersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Calculation = table.Column<string>(type: "text", nullable: false),
                    CalculationHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CalculatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThreeFmResult", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ThreeFmResult_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ThreeFmResult_GoogleActivityCompletion_CompletionId",
                        column: x => x.CompletionId,
                        principalTable: "GoogleActivityCompletion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ThreeFmResult_GoogleFormRegistration_RegistrationId",
                        column: x => x.RegistrationId,
                        principalTable: "GoogleFormRegistration",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ThreeFmResult_GoogleResponseRevision_RevisionId",
                        column: x => x.RevisionId,
                        principalTable: "GoogleResponseRevision",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ThreeFmResult_ThreeFmVersion_VersionId",
                        column: x => x.VersionId,
                        principalTable: "ThreeFmVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_PointAward_Source",
                table: "PointAwards",
                sql: "(\"Kind\" IN ('initial', 'followup', 'common', 'day', 'threefm') AND \"CompletionId\" IS NOT NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NULL)\nOR (\"Kind\" = 'live' AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NOT NULL AND \"VideoId\" IS NULL)\nOR (\"Kind\" = 'community' AND \"EventKey\" = 'whatsapp' AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NULL)\nOR (\"Kind\" IN ('lesson', 'recording') AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_GoogleActivityDefinition_ThreeFm",
                table: "GoogleActivityDefinition",
                column: "Kind",
                unique: true,
                filter: "\"Kind\" = 'threefm'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GoogleActivity_Kind",
                table: "GoogleActivityDefinition",
                sql: "\"Kind\" IN ('proof', 'common', 'day', 'initial', 'followup', 'threefm')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GoogleCompletion_Kind",
                table: "GoogleActivityCompletion",
                sql: "\"Kind\" IN ('common', 'day', 'initial', 'followup', 'threefm')");

            migrationBuilder.CreateIndex(
                name: "IX_ThreeFmDraft_UpdatedBy",
                table: "ThreeFmDraft",
                column: "UpdatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ThreeFmResult_CompletionId",
                table: "ThreeFmResult",
                column: "CompletionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThreeFmResult_RegistrationId_Id",
                table: "ThreeFmResult",
                columns: new[] { "RegistrationId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ThreeFmResult_RevisionId",
                table: "ThreeFmResult",
                column: "RevisionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThreeFmResult_UserId_ActivityId",
                table: "ThreeFmResult",
                columns: new[] { "UserId", "ActivityId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThreeFmResult_VersionId",
                table: "ThreeFmResult",
                column: "VersionId");

            migrationBuilder.CreateIndex(
                name: "IX_ThreeFmVersion_PublishedBy",
                table: "ThreeFmVersion",
                column: "PublishedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ThreeFmVersion_RegistrationId_Number",
                table: "ThreeFmVersion",
                columns: new[] { "RegistrationId", "Number" },
                unique: true);

            // Versões publicadas e resultados do 3FM são imutáveis no banco, independentemente da aplicação.
            // Exclusão só é aceita na limpeza de fixtures sintéticas do ambiente Test (SET LOCAL explícito).
            migrationBuilder.Sql("""
                CREATE FUNCTION reconexao_threefm_immutable() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                  IF TG_OP = 'DELETE' AND current_setting('reconexao.threefm_test_cleanup', true) = 'on' THEN RETURN OLD; END IF;
                  RAISE EXCEPTION 'Registro 3FM publicado é imutável.' USING ERRCODE = 'P3F01';
                END $$;
                CREATE TRIGGER threefm_version_immutable BEFORE UPDATE OR DELETE ON "ThreeFmVersion"
                  FOR EACH ROW EXECUTE FUNCTION reconexao_threefm_immutable();
                CREATE TRIGGER threefm_result_immutable BEFORE UPDATE OR DELETE ON "ThreeFmResult"
                  FOR EACH ROW EXECUTE FUNCTION reconexao_threefm_immutable();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER threefm_result_immutable ON "ThreeFmResult";
                DROP TRIGGER threefm_version_immutable ON "ThreeFmVersion";
                DROP FUNCTION reconexao_threefm_immutable();
                """);

            migrationBuilder.DropTable(
                name: "ThreeFmDraft");

            migrationBuilder.DropTable(
                name: "ThreeFmResult");

            migrationBuilder.DropTable(
                name: "ThreeFmVersion");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PointAward_Source",
                table: "PointAwards");

            migrationBuilder.DropIndex(
                name: "IX_GoogleActivityDefinition_ThreeFm",
                table: "GoogleActivityDefinition");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GoogleActivity_Kind",
                table: "GoogleActivityDefinition");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GoogleCompletion_Kind",
                table: "GoogleActivityCompletion");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PointAward_Source",
                table: "PointAwards",
                sql: "(\"Kind\" IN ('initial', 'followup', 'common', 'day') AND \"CompletionId\" IS NOT NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NULL)\nOR (\"Kind\" = 'live' AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NOT NULL AND \"VideoId\" IS NULL)\nOR (\"Kind\" = 'community' AND \"EventKey\" = 'whatsapp' AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NULL)\nOR (\"Kind\" IN ('lesson', 'recording') AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GoogleActivity_Kind",
                table: "GoogleActivityDefinition",
                sql: "\"Kind\" IN ('proof', 'common', 'day', 'initial', 'followup')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GoogleCompletion_Kind",
                table: "GoogleActivityCompletion",
                sql: "\"Kind\" IN ('common', 'day', 'initial', 'followup')");
        }
    }
}
