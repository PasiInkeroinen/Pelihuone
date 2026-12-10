using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pelihuone.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PoistaCheckIn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Policy_CheckInGracePeriod",
                table: "Rooms");

            migrationBuilder.AddColumn<long>(
                name: "EndedEarlyAt",
                table: "Bookings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "EndedEarlyBy",
                table: "Bookings",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EndedEarlyAt",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "EndedEarlyBy",
                table: "Bookings");

            migrationBuilder.AddColumn<long>(
                name: "Policy_CheckInGracePeriod",
                table: "Rooms",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);
        }
    }
}
