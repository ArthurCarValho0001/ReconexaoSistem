using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Reconexao.Api.Migrations;

[DbContext(typeof(FoundationDbContext))]
[Migration("20261208220000_PointAwardOwner")]
public sealed class PointAwardOwner : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddForeignKey(name: "FK_PointAwards_AspNetUsers_UserId", table: "PointAwards",
            column: "UserId", principalTable: "AspNetUsers", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropForeignKey(name: "FK_PointAwards_AspNetUsers_UserId", table: "PointAwards");
}
