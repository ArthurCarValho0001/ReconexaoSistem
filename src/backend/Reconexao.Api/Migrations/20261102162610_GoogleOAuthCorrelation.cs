using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace Reconexao.Api.Migrations
{
 public partial class GoogleOAuthCorrelation : Migration
 {
  protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.AddColumn<string>(name: "CorrelationHash", table: "GoogleAttempt", type: "text", nullable: false, defaultValue: "");
  protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropColumn(name: "CorrelationHash", table: "GoogleAttempt");
 }
}
