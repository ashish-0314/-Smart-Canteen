using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartCanteen.API.Data.Migrations
{
    /// <inheritdoc />
    public partial class QrTableOrderingPhase6 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_OrderStatus",
                schema: "canteen",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_OrderType",
                schema: "canteen",
                table: "Orders");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                schema: "canteen",
                table: "Orders",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<byte[]>(
                name: "GuestAccessTokenHash",
                schema: "canteen",
                table: "Orders",
                type: "binary(32)",
                fixedLength: true,
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuestName",
                schema: "canteen",
                table: "Orders",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TableId",
                schema: "canteen",
                table: "Orders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TableNumber",
                schema: "canteen",
                table: "Orders",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CanteenTables",
                schema: "canteen",
                columns: table => new
                {
                    TableId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TableNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    QrTokenHash = table.Column<byte[]>(type: "binary(32)", fixedLength: true, maxLength: 32, nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    QrRotatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CanteenTables", x => x.TableId);
                    table.CheckConstraint("CK_CanteenTables_Capacity", "[Capacity] BETWEEN 1 AND 30");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TableId_OrderStatus",
                schema: "canteen",
                table: "Orders",
                columns: new[] { "TableId", "OrderStatus" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_DineInTable",
                schema: "canteen",
                table: "Orders",
                sql: "([OrderType] <> 'DineIn' AND [TableId] IS NULL) OR ([OrderType] = 'DineIn' AND [TableId] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_OrderStatus",
                schema: "canteen",
                table: "Orders",
                sql: "[OrderStatus] IN ('Pending', 'Accepted', 'Preparing', 'Ready', 'Served', 'Collected', 'Cancelled')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_OrderType",
                schema: "canteen",
                table: "Orders",
                sql: "[OrderType] IN ('Takeaway', 'PreOrder', 'DineIn')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_Owner",
                schema: "canteen",
                table: "Orders",
                sql: "([UserId] IS NOT NULL) OR ([OrderType] = 'DineIn' AND [GuestAccessTokenHash] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_CanteenTables_IsActive",
                schema: "canteen",
                table: "CanteenTables",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_CanteenTables_QrTokenHash",
                schema: "canteen",
                table: "CanteenTables",
                column: "QrTokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CanteenTables_TableNumber",
                schema: "canteen",
                table: "CanteenTables",
                column: "TableNumber",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_CanteenTables_TableId",
                schema: "canteen",
                table: "Orders",
                column: "TableId",
                principalSchema: "canteen",
                principalTable: "CanteenTables",
                principalColumn: "TableId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Orders_CanteenTables_TableId",
                schema: "canteen",
                table: "Orders");

            migrationBuilder.DropTable(
                name: "CanteenTables",
                schema: "canteen");

            migrationBuilder.DropIndex(
                name: "IX_Orders_TableId_OrderStatus",
                schema: "canteen",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_DineInTable",
                schema: "canteen",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_OrderStatus",
                schema: "canteen",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_OrderType",
                schema: "canteen",
                table: "Orders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Orders_Owner",
                schema: "canteen",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "GuestAccessTokenHash",
                schema: "canteen",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "GuestName",
                schema: "canteen",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "TableId",
                schema: "canteen",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "TableNumber",
                schema: "canteen",
                table: "Orders");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                schema: "canteen",
                table: "Orders",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_OrderStatus",
                schema: "canteen",
                table: "Orders",
                sql: "[OrderStatus] IN ('Pending', 'Accepted', 'Preparing', 'Ready', 'Collected', 'Cancelled')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Orders_OrderType",
                schema: "canteen",
                table: "Orders",
                sql: "[OrderType] IN ('Takeaway', 'PreOrder')");
        }
    }
}
