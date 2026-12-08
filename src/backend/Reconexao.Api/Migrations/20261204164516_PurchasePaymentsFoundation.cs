using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Reconexao.Api.Migrations
{
    /// <inheritdoc />
    public partial class PurchasePaymentsFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PurchaseOrderId",
                table: "LearningGrants",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PurchaseOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BuyerEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Provider = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    ProviderOrderRef = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Kind = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    Status = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    AmountCents = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReversedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseOrders", x => x.Id);
                    table.CheckConstraint("CK_PurchaseOrder_Amount", "\"AmountCents\" > 0");
                    table.CheckConstraint("CK_PurchaseOrder_Kind", "\"Kind\" IN ('initial', 'renewal')");
                    table.CheckConstraint("CK_PurchaseOrder_Status", "\"Status\" IN ('pending', 'confirmed', 'refunded', 'chargeback')");
                });

            migrationBuilder.CreateTable(
                name: "PaymentEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Provider = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    EventRef = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Kind = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    AmountCents = table.Column<long>(type: "bigint", nullable: false),
                    ReceivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentEvents", x => x.Id);
                    table.CheckConstraint("CK_PaymentEvent_Amount", "\"AmountCents\" > 0");
                    table.CheckConstraint("CK_PaymentEvent_Kind", "\"Kind\" IN ('confirmed', 'refunded', 'chargeback')");
                    table.ForeignKey(
                        name: "FK_PaymentEvents_PurchaseOrders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "PurchaseOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LearningGrants_PurchaseOrderId",
                table: "LearningGrants",
                column: "PurchaseOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentEvents_OrderId",
                table: "PaymentEvents",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentEvents_Provider_EventRef",
                table: "PaymentEvents",
                columns: new[] { "Provider", "EventRef" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_BuyerEmail_CreatedAt",
                table: "PurchaseOrders",
                columns: new[] { "BuyerEmail", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_Provider_ProviderOrderRef",
                table: "PurchaseOrders",
                columns: new[] { "Provider", "ProviderOrderRef" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_LearningGrants_PurchaseOrders_PurchaseOrderId",
                table: "LearningGrants",
                column: "PurchaseOrderId",
                principalTable: "PurchaseOrders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LearningGrants_PurchaseOrders_PurchaseOrderId",
                table: "LearningGrants");

            migrationBuilder.DropTable(
                name: "PaymentEvents");

            migrationBuilder.DropTable(
                name: "PurchaseOrders");

            migrationBuilder.DropIndex(
                name: "IX_LearningGrants_PurchaseOrderId",
                table: "LearningGrants");

            migrationBuilder.DropColumn(
                name: "PurchaseOrderId",
                table: "LearningGrants");
        }
    }
}
