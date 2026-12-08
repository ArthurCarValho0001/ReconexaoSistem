using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reconexao.Api.Migrations
{
    /// <inheritdoc />
    public partial class CommunityClickAward : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PointAward_Source",
                table: "PointAwards");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PointAward_Source",
                table: "PointAwards",
                sql: "(\"Kind\" IN ('initial', 'followup', 'common', 'day') AND \"CompletionId\" IS NOT NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NULL)\nOR (\"Kind\" = 'live' AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NOT NULL AND \"VideoId\" IS NULL)\nOR (\"Kind\" = 'community' AND \"EventKey\" = 'whatsapp' AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NULL)\nOR (\"Kind\" IN ('lesson', 'recording') AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PointAward_Source",
                table: "PointAwards");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PointAward_Source",
                table: "PointAwards",
                sql: "(\"Kind\" IN ('initial', 'followup', 'common', 'day') AND \"CompletionId\" IS NOT NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NULL)\nOR (\"Kind\" = 'live' AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NOT NULL AND \"VideoId\" IS NULL)\nOR (\"Kind\" IN ('lesson', 'recording') AND \"CompletionId\" IS NULL AND \"MeetingId\" IS NULL AND \"VideoId\" IS NOT NULL)");
        }
    }
}
