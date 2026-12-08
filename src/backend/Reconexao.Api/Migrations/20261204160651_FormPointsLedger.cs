using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Reconexao.Api.Migrations
{
    /// <inheritdoc />
    public partial class FormPointsLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PointAwards",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    EventKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CompletionId = table.Column<long>(type: "bigint", nullable: false),
                    Points = table.Column<int>(type: "integer", nullable: false),
                    GrantedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PointAwards", x => x.Id);
                    table.CheckConstraint("CK_PointAward_Kind", "\"Kind\" IN ('initial', 'followup', 'common', 'day')");
                    table.CheckConstraint("CK_PointAward_Value", "\"Points\" = 10");
                    table.ForeignKey(
                        name: "FK_PointAwards_GoogleActivityCompletion_CompletionId",
                        column: x => x.CompletionId,
                        principalTable: "GoogleActivityCompletion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PointAwards_CompletionId",
                table: "PointAwards",
                column: "CompletionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PointAwards_UserId_GrantedAt_Id",
                table: "PointAwards",
                columns: new[] { "UserId", "GrantedAt", "Id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "IX_PointAwards_UserId_Kind_EventKey",
                table: "PointAwards",
                columns: new[] { "UserId", "Kind", "EventKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PointAwards");
        }
    }
}
