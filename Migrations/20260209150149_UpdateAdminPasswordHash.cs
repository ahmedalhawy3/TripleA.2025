using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SimpleAccountingAppNew.Migrations
{
    /// <inheritdoc />
    public partial class UpdateAdminPasswordHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 1,
                column: "PasswordHash",
                value: "DzZJdzqzEh/VUTBsWiPw/zCllCRX8HXIaLNPUOhkyU2Y/gV+wHp1d93euzLzaVa7");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 1,
                column: "PasswordHash",
                value: "AQAAAAEAACcQAAAAEPx6U/0+wUqWf8nJgV1Y1H+yB/x0p7zJ5jB1jL0jD7lJ0lT5jU8b5Q+lD1dY5jH1lA==");
        }
    }
}
