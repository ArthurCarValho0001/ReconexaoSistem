using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reconexao.Api.Migrations
{
    /// <inheritdoc />
    public partial class CatalogActivationNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "GrantedBy",
                table: "LearningGrants",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<Guid>(
                name: "LessonId",
                table: "GoogleFormRegistration",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ModuleId",
                table: "GoogleFormRegistration",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "NotificationEmails",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    InvitationId = table.Column<Guid>(type: "uuid", nullable: true),
                    StudentId = table.Column<string>(type: "text", nullable: true),
                    AccessEndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ProtectedContent = table.Column<string>(type: "text", nullable: true),
                    QueuedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    NextAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationEmails", x => x.Id);
                    table.CheckConstraint("CK_NotificationEmail_Source", "(\"Kind\" = 'activation' AND \"InvitationId\" IS NOT NULL AND \"StudentId\" IS NULL AND \"AccessEndsAt\" IS NULL)\nOR (\"Kind\" IN ('expires_soon', 'expired') AND \"InvitationId\" IS NULL AND \"StudentId\" IS NOT NULL AND \"AccessEndsAt\" IS NOT NULL)");
                    table.CheckConstraint("CK_NotificationEmail_State", "\"Attempts\" >= 0 AND (\"Status\" IN ('pending', 'retry') AND \"CompletedAt\" IS NULL\nOR \"Status\" IN ('delivered', 'captured_local', 'cancelled') AND \"CompletedAt\" IS NOT NULL)");
                });

            migrationBuilder.CreateTable(
                name: "PurchaseActivationInvitations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: true),
                    TokenHash = table.Column<byte[]>(type: "bytea", nullable: false),
                    IssuedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UsedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    InvalidatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseActivationInvitations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PurchaseActivationInvitations_PurchaseOrders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "PurchaseOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_LearningGrant_Source",
                table: "LearningGrants",
                sql: "\"PurchaseOrderId\" IS NOT NULL OR \"GrantedBy\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_GoogleFormRegistration_LessonId",
                table: "GoogleFormRegistration",
                column: "LessonId");

            migrationBuilder.CreateIndex(
                name: "IX_GoogleFormRegistration_ModuleId",
                table: "GoogleFormRegistration",
                column: "ModuleId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Form_CatalogPlacement",
                table: "GoogleFormRegistration",
                sql: "(\"ModuleId\" IS NULL AND \"LessonId\" IS NULL) OR (\"Kind\" = 'common' AND num_nonnulls(\"ModuleId\", \"LessonId\") = 1)");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationEmails_InvitationId",
                table: "NotificationEmails",
                column: "InvitationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationEmails_Status_NextAttemptAt",
                table: "NotificationEmails",
                columns: new[] { "Status", "NextAttemptAt" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationEmails_StudentId_AccessEndsAt_Kind",
                table: "NotificationEmails",
                columns: new[] { "StudentId", "AccessEndsAt", "Kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseActivationInvitations_OrderId",
                table: "PurchaseActivationInvitations",
                column: "OrderId",
                unique: true,
                filter: "\"UsedAt\" IS NULL AND \"InvalidatedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseActivationInvitations_OrderId_RequestId",
                table: "PurchaseActivationInvitations",
                columns: new[] { "OrderId", "RequestId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_GoogleFormRegistration_CourseLesson_LessonId",
                table: "GoogleFormRegistration",
                column: "LessonId",
                principalTable: "CourseLesson",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_GoogleFormRegistration_CourseModule_ModuleId",
                table: "GoogleFormRegistration",
                column: "ModuleId",
                principalTable: "CourseModule",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GoogleFormRegistration_CourseLesson_LessonId",
                table: "GoogleFormRegistration");

            migrationBuilder.DropForeignKey(
                name: "FK_GoogleFormRegistration_CourseModule_ModuleId",
                table: "GoogleFormRegistration");

            migrationBuilder.DropTable(
                name: "NotificationEmails");

            migrationBuilder.DropTable(
                name: "PurchaseActivationInvitations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LearningGrant_Source",
                table: "LearningGrants");

            migrationBuilder.DropIndex(
                name: "IX_GoogleFormRegistration_LessonId",
                table: "GoogleFormRegistration");

            migrationBuilder.DropIndex(
                name: "IX_GoogleFormRegistration_ModuleId",
                table: "GoogleFormRegistration");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Form_CatalogPlacement",
                table: "GoogleFormRegistration");

            migrationBuilder.DropColumn(
                name: "LessonId",
                table: "GoogleFormRegistration");

            migrationBuilder.DropColumn(
                name: "ModuleId",
                table: "GoogleFormRegistration");

            migrationBuilder.AlterColumn<string>(
                name: "GrantedBy",
                table: "LearningGrants",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }
    }
}
