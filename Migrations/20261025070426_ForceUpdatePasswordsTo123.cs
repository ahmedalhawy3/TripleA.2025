using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SimpleAccountingAppNew.Migrations
{
    /// <inheritdoc />
    public partial class ForceUpdatePasswordsTo123 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // تحديث كلمات المرور لجميع المستخدمين لتكون "123"
            // القيم المهاششة مسبقاً باستخدام PasswordHasher.HashPassword("123")
            migrationBuilder.Sql(
                "UPDATE Users SET PasswordHash = 'AQAAAAEAACcQAAAAEOx6U/0+wUqWf8nJgV1Y1H+yB/x0p7zJ5jB1jL0jD7lJ0lT5jU8b5Q+lD1dY5jH1lA==' WHERE Username = 'admin'");
            migrationBuilder.Sql(
                "UPDATE Users SET PasswordHash = 'AQAAAAEAACcQAAAAEOx6U/0+wUqWf8nJgV1Y1H+yB/x0p7zJ5jB1jL0jD7lJ0lT5jU8b5Q+lD1dY5jH1lA==' WHERE Username = 'accountant'");
            migrationBuilder.Sql(
                "UPDATE Users SET PasswordHash = 'AQAAAAEAACcQAAAAEOx6U/0+wUqWf8nJgV1Y1H+yB/x0p7zJ5jB1jL0jD7lJ0lT5jU8b5Q+lD1dY5jH1lA==' WHERE Username = 'viewer'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // استعادة كلمات المرور القديمة
            migrationBuilder.Sql(
                "UPDATE Users SET PasswordHash = 'DzZJdzqzEh/VUTBsWiPw/zCllCRX8HXIaLNPUOhkyU2Y/gV+wHp1d93euzLzaVa7' WHERE Username = 'admin'");
            migrationBuilder.Sql(
                "UPDATE Users SET PasswordHash = 'AQAAAAEAACcQAAAAEPx6U/0+wUqWf8nJgV1Y1H+yB/x0p7zJ5jB1jL0jD7lJ0lT5jU8b5Q+lD1dY5jH1lA==' WHERE Username = 'accountant'");
            migrationBuilder.Sql(
                "UPDATE Users SET PasswordHash = 'AQAAAAEAACcQAAAAEPx6U/0+wUqWf8nJgV1Y1H+yB/x0p7zJ5jB1jL0jD7lJ0lT5jU8b5Q+lD1dY5jH1lA==' WHERE Username = 'viewer'");
        }
    }
}
