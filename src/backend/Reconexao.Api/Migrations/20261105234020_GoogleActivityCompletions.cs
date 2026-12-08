using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Reconexao.Api.Migrations
{
    /// <inheritdoc />
    public partial class GoogleActivityCompletions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GoogleActivityDefinition",
                columns: table => new
                {
                    ActivityId = table.Column<string>(type: "text", nullable: false),
                    Kind = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoogleActivityDefinition", x => x.ActivityId);
                    table.UniqueConstraint("AK_GoogleActivityDefinition_ActivityId_Kind", x => new { x.ActivityId, x.Kind });
                    table.CheckConstraint("CK_GoogleActivity_Kind", "\"Kind\" IN ('proof', 'common', 'day', 'initial', 'followup')");
                });

            migrationBuilder.CreateTable(
                name: "GoogleActivityCompletion",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    ActivityId = table.Column<string>(type: "text", nullable: false),
                    Kind = table.Column<string>(type: "text", nullable: false),
                    RegistrationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RevisionId = table.Column<long>(type: "bigint", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AcceptedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoogleActivityCompletion", x => x.Id);
                    table.CheckConstraint("CK_GoogleCompletion_Kind", "\"Kind\" IN ('common', 'day', 'initial', 'followup')");
                    table.ForeignKey(
                        name: "FK_GoogleActivityCompletion_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GoogleActivityCompletion_GoogleActivityDefinition_ActivityI~",
                        columns: x => new { x.ActivityId, x.Kind },
                        principalTable: "GoogleActivityDefinition",
                        principalColumns: new[] { "ActivityId", "Kind" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GoogleActivityCompletion_GoogleFormRegistration_Registratio~",
                        column: x => x.RegistrationId,
                        principalTable: "GoogleFormRegistration",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GoogleActivityCompletion_GoogleResponseRevision_RevisionId",
                        column: x => x.RevisionId,
                        principalTable: "GoogleResponseRevision",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GoogleActivityCompletion_ActivityId_Kind",
                table: "GoogleActivityCompletion",
                columns: new[] { "ActivityId", "Kind" });

            migrationBuilder.CreateIndex(
                name: "IX_GoogleActivityCompletion_RegistrationId",
                table: "GoogleActivityCompletion",
                column: "RegistrationId");

            migrationBuilder.CreateIndex(
                name: "IX_GoogleActivityCompletion_RevisionId",
                table: "GoogleActivityCompletion",
                column: "RevisionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GoogleActivityCompletion_UserId_ActivityId",
                table: "GoogleActivityCompletion",
                columns: new[] { "UserId", "ActivityId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GoogleActivityCompletion_UserId_Kind",
                table: "GoogleActivityCompletion",
                columns: new[] { "UserId", "Kind" });

            migrationBuilder.CreateIndex(
                name: "IX_GoogleActivityDefinition_Kind",
                table: "GoogleActivityDefinition",
                column: "Kind",
                unique: true,
                filter: "\"Kind\" = 'initial'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GoogleActivityCompletion");

            migrationBuilder.DropTable(
                name: "GoogleActivityDefinition");
        }
    }
}
