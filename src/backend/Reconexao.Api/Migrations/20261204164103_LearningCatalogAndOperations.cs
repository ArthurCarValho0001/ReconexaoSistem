using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Reconexao.Api.Migrations
{
    /// <inheritdoc />
    public partial class LearningCatalogAndOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PointAward_Kind",
                table: "PointAwards");

            migrationBuilder.AlterColumn<long>(
                name: "CompletionId",
                table: "PointAwards",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<Guid>(
                name: "MeetingId",
                table: "PointAwards",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VideoId",
                table: "PointAwards",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CourseModule",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Level = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Published = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseModule", x => x.Id);
                    table.CheckConstraint("CK_CourseModule_Level", "\"Level\" IN (1, 2)");
                    table.CheckConstraint("CK_CourseModule_Position", "\"Position\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "LearningClasses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Capacity = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningClasses", x => x.Id);
                    table.CheckConstraint("CK_LearningClass_Capacity", "\"Capacity\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "LearningGrants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentId = table.Column<string>(type: "text", nullable: false),
                    GrantedBy = table.Column<string>(type: "text", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningGrants", x => x.Id);
                    table.CheckConstraint("CK_LearningGrant_Period", "\"EndsAt\" > \"StartsAt\"");
                    table.ForeignKey(
                        name: "FK_LearningGrants_AspNetUsers_GrantedBy",
                        column: x => x.GrantedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LearningGrants_AspNetUsers_StudentId",
                        column: x => x.StudentId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RenewalPrice",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Cents = table.Column<long>(type: "bigint", nullable: false),
                    SetBy = table.Column<string>(type: "text", nullable: false),
                    SetAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RenewalPrice", x => x.Id);
                    table.CheckConstraint("CK_RenewalPrice_Positive", "\"Cents\" > 0");
                    table.ForeignKey(
                        name: "FK_RenewalPrice_AspNetUsers_SetBy",
                        column: x => x.SetBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CourseLesson",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ModuleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Published = table.Column<bool>(type: "boolean", nullable: false),
                    Archived = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseLesson", x => x.Id);
                    table.CheckConstraint("CK_CourseLesson_Archive", "NOT (\"Published\" AND \"Archived\")");
                    table.CheckConstraint("CK_CourseLesson_Position", "\"Position\" >= 0");
                    table.ForeignKey(
                        name: "FK_CourseLesson_CourseModule_ModuleId",
                        column: x => x.ModuleId,
                        principalTable: "CourseModule",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CourseMaterial",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ModuleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Ebook = table.Column<bool>(type: "boolean", nullable: false),
                    Published = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseMaterial", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseMaterial_CourseModule_ModuleId",
                        column: x => x.ModuleId,
                        principalTable: "CourseModule",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClassEnrollment",
                columns: table => new
                {
                    ClassId = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentId = table.Column<string>(type: "text", nullable: false),
                    AllocatedBy = table.Column<string>(type: "text", nullable: false),
                    AllocatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassEnrollment", x => new { x.ClassId, x.StudentId });
                    table.ForeignKey(
                        name: "FK_ClassEnrollment_AspNetUsers_AllocatedBy",
                        column: x => x.AllocatedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClassEnrollment_AspNetUsers_StudentId",
                        column: x => x.StudentId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClassEnrollment_LearningClasses_ClassId",
                        column: x => x.ClassId,
                        principalTable: "LearningClasses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LearningMeetings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    JoinUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OpensAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ClosesAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Published = table.Column<bool>(type: "boolean", nullable: false),
                    Cancelled = table.Column<bool>(type: "boolean", nullable: false),
                    Mediation = table.Column<bool>(type: "boolean", nullable: false),
                    ClassId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningMeetings", x => x.Id);
                    table.CheckConstraint("CK_LearningMeeting_Window", "\"OpensAt\" <= \"StartsAt\" AND \"StartsAt\" < \"ClosesAt\"");
                    table.ForeignKey(
                        name: "FK_LearningMeetings_LearningClasses_ClassId",
                        column: x => x.ClassId,
                        principalTable: "LearningClasses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LearningNotice",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MeetingId = table.Column<Guid>(type: "uuid", nullable: true),
                    Title = table.Column<string>(type: "character varying(220)", maxLength: 220, nullable: false),
                    Text = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Published = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningNotice", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LearningNotice_LearningMeetings_MeetingId",
                        column: x => x.MeetingId,
                        principalTable: "LearningMeetings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LearningVideos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LessonId = table.Column<Guid>(type: "uuid", nullable: true),
                    MeetingId = table.Column<Guid>(type: "uuid", nullable: true),
                    DurationMs = table.Column<int>(type: "integer", nullable: false),
                    AvailableFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    AvailableUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningVideos", x => x.Id);
                    table.CheckConstraint("CK_LearningVideo_Duration", "\"DurationMs\" > 0");
                    table.CheckConstraint("CK_LearningVideo_Source", "(\"LessonId\" IS NULL) <> (\"MeetingId\" IS NULL)");
                    table.CheckConstraint("CK_LearningVideo_Window", "\"AvailableFrom\" IS NULL OR \"AvailableUntil\" IS NULL OR \"AvailableFrom\" < \"AvailableUntil\"");
                    table.ForeignKey(
                        name: "FK_LearningVideos_CourseLesson_LessonId",
                        column: x => x.LessonId,
                        principalTable: "CourseLesson",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LearningVideos_LearningMeetings_MeetingId",
                        column: x => x.MeetingId,
                        principalTable: "LearningMeetings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VideoViews",
                columns: table => new
                {
                    VideoId = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentId = table.Column<string>(type: "text", nullable: false),
                    PlaybackId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    PositionMs = table.Column<int>(type: "integer", nullable: false),
                    ObservedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Playing = table.Column<bool>(type: "boolean", nullable: false),
                    Intervals = table.Column<string>(type: "jsonb", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoViews", x => new { x.VideoId, x.StudentId });
                    table.ForeignKey(
                        name: "FK_VideoViews_AspNetUsers_StudentId",
                        column: x => x.StudentId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VideoViews_LearningVideos_VideoId",
                        column: x => x.VideoId,
                        principalTable: "LearningVideos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PointAwards_MeetingId",
                table: "PointAwards",
                column: "MeetingId");

            migrationBuilder.CreateIndex(
                name: "IX_PointAwards_VideoId",
                table: "PointAwards",
                column: "VideoId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PointAward_Source",
                table: "PointAwards",
                sql: "(\"Kind\" IN ('initial', 'followup', 'common', 'day') AND \"CompletionId\" IS NOT NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NULL)\nOR (\"Kind\" = 'live' AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NOT NULL AND \"VideoId\" IS NULL)\nOR (\"Kind\" IN ('lesson', 'recording') AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_ClassEnrollment_AllocatedBy",
                table: "ClassEnrollment",
                column: "AllocatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ClassEnrollment_StudentId",
                table: "ClassEnrollment",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseLesson_ModuleId_Position",
                table: "CourseLesson",
                columns: new[] { "ModuleId", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseMaterial_ModuleId",
                table: "CourseMaterial",
                column: "ModuleId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseModule_Level_Position",
                table: "CourseModule",
                columns: new[] { "Level", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_LearningGrants_GrantedBy",
                table: "LearningGrants",
                column: "GrantedBy");

            migrationBuilder.CreateIndex(
                name: "IX_LearningGrants_StudentId_EndsAt",
                table: "LearningGrants",
                columns: new[] { "StudentId", "EndsAt" });

            migrationBuilder.CreateIndex(
                name: "IX_LearningMeetings_ClassId",
                table: "LearningMeetings",
                column: "ClassId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningMeetings_StartsAt",
                table: "LearningMeetings",
                column: "StartsAt");

            migrationBuilder.CreateIndex(
                name: "IX_LearningNotice_CreatedAt",
                table: "LearningNotice",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_LearningNotice_MeetingId",
                table: "LearningNotice",
                column: "MeetingId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningVideos_LessonId",
                table: "LearningVideos",
                column: "LessonId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LearningVideos_MeetingId",
                table: "LearningVideos",
                column: "MeetingId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RenewalPrice_SetBy",
                table: "RenewalPrice",
                column: "SetBy");

            migrationBuilder.CreateIndex(
                name: "IX_VideoViews_StudentId",
                table: "VideoViews",
                column: "StudentId");

            migrationBuilder.AddForeignKey(
                name: "FK_PointAwards_LearningMeetings_MeetingId",
                table: "PointAwards",
                column: "MeetingId",
                principalTable: "LearningMeetings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PointAwards_LearningVideos_VideoId",
                table: "PointAwards",
                column: "VideoId",
                principalTable: "LearningVideos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PointAwards_LearningMeetings_MeetingId",
                table: "PointAwards");

            migrationBuilder.DropForeignKey(
                name: "FK_PointAwards_LearningVideos_VideoId",
                table: "PointAwards");

            migrationBuilder.DropTable(
                name: "ClassEnrollment");

            migrationBuilder.DropTable(
                name: "CourseMaterial");

            migrationBuilder.DropTable(
                name: "LearningGrants");

            migrationBuilder.DropTable(
                name: "LearningNotice");

            migrationBuilder.DropTable(
                name: "RenewalPrice");

            migrationBuilder.DropTable(
                name: "VideoViews");

            migrationBuilder.DropTable(
                name: "LearningVideos");

            migrationBuilder.DropTable(
                name: "CourseLesson");

            migrationBuilder.DropTable(
                name: "LearningMeetings");

            migrationBuilder.DropTable(
                name: "CourseModule");

            migrationBuilder.DropTable(
                name: "LearningClasses");

            migrationBuilder.DropIndex(
                name: "IX_PointAwards_MeetingId",
                table: "PointAwards");

            migrationBuilder.DropIndex(
                name: "IX_PointAwards_VideoId",
                table: "PointAwards");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PointAward_Source",
                table: "PointAwards");

            migrationBuilder.DropColumn(
                name: "MeetingId",
                table: "PointAwards");

            migrationBuilder.DropColumn(
                name: "VideoId",
                table: "PointAwards");

            migrationBuilder.AlterColumn<long>(
                name: "CompletionId",
                table: "PointAwards",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PointAward_Kind",
                table: "PointAwards",
                sql: "\"Kind\" IN ('initial', 'followup', 'common', 'day')");
        }
    }
}
