using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reconexao.Api.Migrations
{
    /// <inheritdoc />
    public partial class RenewalCheckoutOffer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "RenewalPriceId",
                table: "PurchaseOrders",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_RenewalPriceId",
                table: "PurchaseOrders",
                column: "RenewalPriceId");

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseOrders_RenewalPrice_RenewalPriceId",
                table: "PurchaseOrders",
                column: "RenewalPriceId",
                principalTable: "RenewalPrice",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseOrders_RenewalPrice_RenewalPriceId",
                table: "PurchaseOrders");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseOrders_RenewalPriceId",
                table: "PurchaseOrders");

            migrationBuilder.DropColumn(
                name: "RenewalPriceId",
                table: "PurchaseOrders");
        }
    }
}
