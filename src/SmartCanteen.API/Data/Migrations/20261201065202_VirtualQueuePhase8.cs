using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartCanteen.API.Data.Migrations
{
    /// <inheritdoc />
    public partial class VirtualQueuePhase8 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QueueEntries",
                schema: "canteen",
                columns: table => new
                {
                    QueueEntryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QueueToken = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SequenceNumber = table.Column<long>(type: "bigint", nullable: false),
                    QueueStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QueueEntries", x => x.QueueEntryId);
                    table.CheckConstraint("CK_QueueEntries_SequenceNumber", "[SequenceNumber] >= 1");
                    table.CheckConstraint("CK_QueueEntries_Status", "[QueueStatus] IN ('Waiting', 'InProgress', 'Ready', 'Completed', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_QueueEntries_Orders_OrderId",
                        column: x => x.OrderId,
                        principalSchema: "canteen",
                        principalTable: "Orders",
                        principalColumn: "OrderId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QueueSequence",
                schema: "canteen",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    NextValue = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QueueSequence", x => x.Id);
                    table.CheckConstraint("CK_QueueSequence_NextValue", "[NextValue] >= 1");
                    table.CheckConstraint("CK_QueueSequence_Singleton", "[Id] = 1");
                });

            migrationBuilder.InsertData(
                schema: "canteen",
                table: "QueueSequence",
                columns: new[] { "Id", "NextValue" },
                values: new object[] { 1, 1L });

            migrationBuilder.CreateIndex(
                name: "IX_QueueEntries_OrderId",
                schema: "canteen",
                table: "QueueEntries",
                column: "OrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QueueEntries_QueueStatus_SequenceNumber",
                schema: "canteen",
                table: "QueueEntries",
                columns: new[] { "QueueStatus", "SequenceNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_QueueEntries_QueueToken",
                schema: "canteen",
                table: "QueueEntries",
                column: "QueueToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QueueEntries_SequenceNumber",
                schema: "canteen",
                table: "QueueEntries",
                column: "SequenceNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QueueEntries",
                schema: "canteen");

            migrationBuilder.DropTable(
                name: "QueueSequence",
                schema: "canteen");
        }
    }
}
