using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Reconexao.Api.Migrations
{
    /// <inheritdoc />
    public partial class GoogleFormsIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GoogleAttempt",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StateHash = table.Column<string>(type: "text", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    SessionHash = table.Column<string>(type: "text", nullable: false),
                    Purpose = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    ProtectedData = table.Column<string>(type: "text", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoogleAttempt", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GoogleAttempt_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GoogleAuditEvent",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Event = table.Column<string>(type: "text", nullable: false),
                    ActorId = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoogleAuditEvent", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GoogleFormRegistration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FormId = table.Column<string>(type: "text", nullable: false),
                    ActivityId = table.Column<string>(type: "text", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<string>(type: "text", nullable: false),
                    DayDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Snapshot = table.Column<string>(type: "text", nullable: false),
                    SnapshotHash = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    RegisteredBy = table.Column<string>(type: "text", nullable: false),
                    RegisteredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Watermark = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastCompleteScanAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastSyncAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    NextSyncAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastError = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoogleFormRegistration", x => x.Id);
                    table.CheckConstraint("CK_GoogleForm_Version", "\"Version\" > 0");
                    table.ForeignKey(
                        name: "FK_GoogleFormRegistration_AspNetUsers_RegisteredBy",
                        column: x => x.RegisteredBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GoogleIdentityLink",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Issuer = table.Column<string>(type: "text", nullable: false),
                    Subject = table.Column<string>(type: "text", nullable: false),
                    Email = table.Column<string>(type: "text", nullable: false),
                    LinkedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoogleIdentityLink", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_GoogleIdentityLink_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GoogleOwnerAuthorization",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Subject = table.Column<string>(type: "text", nullable: false),
                    ProtectedTokens = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    AuthorizedBy = table.Column<string>(type: "text", nullable: false),
                    AuthorizedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoogleOwnerAuthorization", x => x.Id);
                    table.CheckConstraint("CK_GoogleOwner_Single", "\"Id\" = 1");
                    table.ForeignKey(
                        name: "FK_GoogleOwnerAuthorization_AspNetUsers_AuthorizedBy",
                        column: x => x.AuthorizedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GoogleImportedResponse",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RegistrationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ResponseId = table.Column<string>(type: "text", nullable: false),
                    ContentHash = table.Column<string>(type: "text", nullable: false),
                    ProtectedResponse = table.Column<string>(type: "text", nullable: false),
                    AssociatedUserId = table.Column<string>(type: "text", nullable: true),
                    State = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReceivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProcessedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoogleImportedResponse", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GoogleImportedResponse_AspNetUsers_AssociatedUserId",
                        column: x => x.AssociatedUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GoogleImportedResponse_GoogleFormRegistration_RegistrationId",
                        column: x => x.RegistrationId,
                        principalTable: "GoogleFormRegistration",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GoogleResponseRevision",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ResponseId = table.Column<long>(type: "bigint", nullable: false),
                    ContentHash = table.Column<string>(type: "text", nullable: false),
                    ProtectedResponse = table.Column<string>(type: "text", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ObservedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoogleResponseRevision", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GoogleResponseRevision_GoogleImportedResponse_ResponseId",
                        column: x => x.ResponseId,
                        principalTable: "GoogleImportedResponse",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GoogleAttempt_ExpiresAt",
                table: "GoogleAttempt",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_GoogleAttempt_StateHash",
                table: "GoogleAttempt",
                column: "StateHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GoogleAttempt_UserId",
                table: "GoogleAttempt",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_GoogleAuditEvent_CreatedAt",
                table: "GoogleAuditEvent",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_GoogleFormRegistration_ActivityId_Version",
                table: "GoogleFormRegistration",
                columns: new[] { "ActivityId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GoogleFormRegistration_FormId",
                table: "GoogleFormRegistration",
                column: "FormId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GoogleFormRegistration_NextSyncAt",
                table: "GoogleFormRegistration",
                column: "NextSyncAt");

            migrationBuilder.CreateIndex(
                name: "IX_GoogleFormRegistration_RegisteredBy",
                table: "GoogleFormRegistration",
                column: "RegisteredBy");

            migrationBuilder.CreateIndex(
                name: "IX_GoogleIdentityLink_Email",
                table: "GoogleIdentityLink",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GoogleIdentityLink_Issuer_Subject",
                table: "GoogleIdentityLink",
                columns: new[] { "Issuer", "Subject" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GoogleImportedResponse_AssociatedUserId",
                table: "GoogleImportedResponse",
                column: "AssociatedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_GoogleImportedResponse_RegistrationId_ResponseId",
                table: "GoogleImportedResponse",
                columns: new[] { "RegistrationId", "ResponseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GoogleOwnerAuthorization_AuthorizedBy",
                table: "GoogleOwnerAuthorization",
                column: "AuthorizedBy");

            migrationBuilder.CreateIndex(
                name: "IX_GoogleResponseRevision_ResponseId_SubmittedAt_ContentHash",
                table: "GoogleResponseRevision",
                columns: new[] { "ResponseId", "SubmittedAt", "ContentHash" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GoogleAttempt");

            migrationBuilder.DropTable(
                name: "GoogleAuditEvent");

            migrationBuilder.DropTable(
                name: "GoogleIdentityLink");

            migrationBuilder.DropTable(
                name: "GoogleOwnerAuthorization");

            migrationBuilder.DropTable(
                name: "GoogleResponseRevision");

            migrationBuilder.DropTable(
                name: "GoogleImportedResponse");

            migrationBuilder.DropTable(
                name: "GoogleFormRegistration");
        }
    }
}
