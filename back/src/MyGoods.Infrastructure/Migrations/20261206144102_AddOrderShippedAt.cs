using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyGoods.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderShippedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ShippedAt",
                table: "Orders",
                type: "timestamp with time zone",
                nullable: true);

            // У уже отправленных и доставленных заказов точной даты отправки нет —
            // берём дату последнего изменения (для старых данных это ближайшее, что известно)
            migrationBuilder.Sql("UPDATE \"Orders\" SET \"ShippedAt\" = COALESCE(\"UpdatedAt\", \"CreatedAt\") WHERE \"Status\" IN (4, 5)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ShippedAt",
                table: "Orders");
        }
    }
}
