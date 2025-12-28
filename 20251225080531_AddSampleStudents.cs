using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace HostelProject.Migrations
{
    /// <inheritdoc />
    public partial class AddSampleStudents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Students",
                columns: new[] { "StudentId", "CheckInDate", "CheckOutDate", "Contact", "Email", "Name", "RoomId", "Status", "StudentCode" },
                values: new object[,]
                {
                    { 1, null, null, "03123456789", "john.smith@university.edu", "John Smith", null, "Active", "STU001" },
                    { 2, null, null, "03234567890", "sarah.johnson@university.edu", "Sarah Johnson", null, "Active", "STU002" },
                    { 3, null, null, "03345678901", "michael.chen@university.edu", "Michael Chen", null, "Active", "STU003" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Students",
                keyColumn: "StudentId",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Students",
                keyColumn: "StudentId",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Students",
                keyColumn: "StudentId",
                keyValue: 3);
        }
    }
}
