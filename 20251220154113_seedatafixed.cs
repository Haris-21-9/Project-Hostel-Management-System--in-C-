using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HostelProject.Migrations
{
    /// <inheritdoc />
    public partial class seedatafixed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserId",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "UserId",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2025, 12, 20, 20, 29, 34, 910, DateTimeKind.Local).AddTicks(7677));
        }
    }
}
