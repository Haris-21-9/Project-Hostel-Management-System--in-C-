using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HostelProject.Migrations
{
    /// <inheritdoc />
    public partial class AddHarisStudent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Students",
                columns: new[] { "StudentId", "CheckInDate", "CheckOutDate", "Contact", "Email", "Name", "RoomId", "Status", "StudentCode" },
                values: new object[] { 4, null, null, "03123456789", "203119@students.au.edu.pk", "Haris Javed", null, "Active", "203119" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Students",
                keyColumn: "StudentId",
                keyValue: 4);
        }
    }
}
