using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Reconexao.Api.Migrations
{
    /// <inheritdoc />
    public partial class NativeFormsPlatform : Migration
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

            migrationBuilder.AlterColumn<long>(
                name: "RevisionId",
                table: "GoogleActivityCompletion",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<Guid>(
                name: "RegistrationId",
                table: "GoogleActivityCompletion",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "NativeSubmissionId",
                table: "GoogleActivityCompletion",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "NativeFormVersion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ActivityId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    DayDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ModuleId = table.Column<Guid>(type: "uuid", nullable: true),
                    LessonId = table.Column<Guid>(type: "uuid", nullable: true),
                    OpensAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClosesAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NativeFormVersion", x => x.Id);
                    table.CheckConstraint("CK_NativeForm_Day", "(\"Kind\" = 'day') = (\"DayDate\" IS NOT NULL)");
                    table.CheckConstraint("CK_NativeForm_Placement", "num_nonnulls(\"ModuleId\",\"LessonId\") <= 1 AND (\"Kind\" = 'common' OR num_nonnulls(\"ModuleId\",\"LessonId\") = 0)");
                    table.CheckConstraint("CK_NativeForm_State", "\"Status\" IN ('draft','published','archived') AND \"Version\" > 0 AND \"Revision\" > 0");
                    table.CheckConstraint("CK_NativeForm_Window", "\"OpensAt\" IS NULL OR \"ClosesAt\" IS NULL OR \"OpensAt\" < \"ClosesAt\"");
                    table.ForeignKey(
                        name: "FK_NativeFormVersion_AspNetUsers_CreatedBy",
                        column: x => x.CreatedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NativeFormVersion_CourseLesson_LessonId",
                        column: x => x.LessonId,
                        principalTable: "CourseLesson",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NativeFormVersion_CourseModule_ModuleId",
                        column: x => x.ModuleId,
                        principalTable: "CourseModule",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NativeFormVersion_GoogleActivityDefinition_ActivityId_Kind",
                        columns: x => new { x.ActivityId, x.Kind },
                        principalTable: "GoogleActivityDefinition",
                        principalColumns: new[] { "ActivityId", "Kind" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NativeFormAudit",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FormVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<string>(type: "text", nullable: false),
                    Action = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NativeFormAudit", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NativeFormAudit_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NativeFormAudit_NativeFormVersion_FormVersionId",
                        column: x => x.FormVersionId,
                        principalTable: "NativeFormVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NativeSubmission",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FormVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    ProtectedAnswers = table.Column<string>(type: "text", nullable: false),
                    ProtectedResult = table.Column<string>(type: "text", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NativeSubmission", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NativeSubmission_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NativeSubmission_NativeFormVersion_FormVersionId",
                        column: x => x.FormVersionId,
                        principalTable: "NativeFormVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_PointAward_Source",
                table: "PointAwards",
                sql: "(\"Kind\" IN ('initial', 'followup', 'common', 'day', 'threefm') AND \"CompletionId\" IS NOT NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NULL)\r\nOR (\"Kind\" = 'live' AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NOT NULL AND \"VideoId\" IS NULL)\r\nOR (\"Kind\" = 'community' AND \"EventKey\" = 'whatsapp' AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NULL)\r\nOR (\"Kind\" IN ('lesson', 'recording') AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GoogleActivity_Kind",
                table: "GoogleActivityDefinition",
                sql: "\"Kind\" IN ('proof', 'common', 'day', 'initial', 'followup', 'threefm')");

            migrationBuilder.CreateIndex(
                name: "IX_GoogleActivityCompletion_NativeSubmissionId",
                table: "GoogleActivityCompletion",
                column: "NativeSubmissionId",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Completion_Source",
                table: "GoogleActivityCompletion",
                sql: "(\"RegistrationId\" IS NOT NULL AND \"RevisionId\" IS NOT NULL AND \"NativeSubmissionId\" IS NULL) OR (\"RegistrationId\" IS NULL AND \"RevisionId\" IS NULL AND \"NativeSubmissionId\" IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GoogleCompletion_Kind",
                table: "GoogleActivityCompletion",
                sql: "\"Kind\" IN ('common', 'day', 'initial', 'followup', 'threefm')");

            migrationBuilder.CreateIndex(
                name: "IX_NativeFormAudit_ActorId",
                table: "NativeFormAudit",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_NativeFormAudit_FormVersionId_CreatedAt",
                table: "NativeFormAudit",
                columns: new[] { "FormVersionId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_NativeFormVersion_ActivityId_Kind",
                table: "NativeFormVersion",
                columns: new[] { "ActivityId", "Kind" });

            migrationBuilder.CreateIndex(
                name: "IX_NativeFormVersion_ActivityId_Version",
                table: "NativeFormVersion",
                columns: new[] { "ActivityId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NativeFormVersion_CreatedBy",
                table: "NativeFormVersion",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_NativeFormVersion_LessonId",
                table: "NativeFormVersion",
                column: "LessonId");

            migrationBuilder.CreateIndex(
                name: "IX_NativeFormVersion_ModuleId",
                table: "NativeFormVersion",
                column: "ModuleId");

            migrationBuilder.CreateIndex(
                name: "IX_NativeSubmission_FormVersionId",
                table: "NativeSubmission",
                column: "FormVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_NativeSubmission_UserId_FormVersionId",
                table: "NativeSubmission",
                columns: new[] { "UserId", "FormVersionId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_GoogleActivityCompletion_NativeSubmission_NativeSubmissionId",
                table: "GoogleActivityCompletion",
                column: "NativeSubmissionId",
                principalTable: "NativeSubmission",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql("""
                CREATE FUNCTION native_form_history_guard() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF TG_OP = 'DELETE' THEN
                        IF EXISTS (SELECT 1 FROM "NativeSubmission" WHERE "FormVersionId" = OLD."Id" AND "SubmittedAt" IS NOT NULL) THEN
                            RAISE EXCEPTION 'Native form history is immutable' USING ERRCODE = '23514';
                        END IF;
                        RETURN OLD;
                    END IF;
                    IF OLD."Status" IN ('published','archived') AND
                        ((to_jsonb(OLD) - 'Status' - 'Revision') IS DISTINCT FROM (to_jsonb(NEW) - 'Status' - 'Revision')
                         OR NEW."Status" NOT IN ('published','archived') OR OLD."Status" = 'archived' AND NEW."Status" <> 'archived') THEN
                        RAISE EXCEPTION 'Published native form is immutable' USING ERRCODE = '23514';
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER native_form_history_guard BEFORE UPDATE OR DELETE ON "NativeFormVersion"
                    FOR EACH ROW EXECUTE FUNCTION native_form_history_guard();
                CREATE FUNCTION native_submission_history_guard() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF OLD."SubmittedAt" IS NOT NULL AND to_jsonb(OLD) IS DISTINCT FROM to_jsonb(NEW) THEN
                        RAISE EXCEPTION 'Submitted native answer is immutable' USING ERRCODE = '23514';
                    END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER native_submission_history_guard BEFORE UPDATE ON "NativeSubmission"
                    FOR EACH ROW EXECUTE FUNCTION native_submission_history_guard();
                """);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM "NativeSubmission" WHERE "SubmittedAt" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Rollback blocked: preserve native response history';
                    END IF;
                END $$;
                DROP TRIGGER native_submission_history_guard ON "NativeSubmission";
                DROP FUNCTION native_submission_history_guard();
                DROP TRIGGER native_form_history_guard ON "NativeFormVersion";
                DROP FUNCTION native_form_history_guard();
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_GoogleActivityCompletion_NativeSubmission_NativeSubmissionId",
                table: "GoogleActivityCompletion");

            migrationBuilder.DropTable(
                name: "NativeFormAudit");

            migrationBuilder.DropTable(
                name: "NativeSubmission");

            migrationBuilder.DropTable(
                name: "NativeFormVersion");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PointAward_Source",
                table: "PointAwards");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GoogleActivity_Kind",
                table: "GoogleActivityDefinition");

            migrationBuilder.DropIndex(
                name: "IX_GoogleActivityCompletion_NativeSubmissionId",
                table: "GoogleActivityCompletion");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Completion_Source",
                table: "GoogleActivityCompletion");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GoogleCompletion_Kind",
                table: "GoogleActivityCompletion");

            migrationBuilder.DropColumn(
                name: "NativeSubmissionId",
                table: "GoogleActivityCompletion");

            migrationBuilder.AlterColumn<long>(
                name: "RevisionId",
                table: "GoogleActivityCompletion",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "RegistrationId",
                table: "GoogleActivityCompletion",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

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
