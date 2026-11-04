using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SimpleAccountingAppNew.Migrations
{
    /// <inheritdoc />
    public partial class UpdatePasswordToAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // تحديث كلمة المرور لتكون admin (مثل اسم المستخدم)
            migrationBuilder.Sql(
                "UPDATE Users SET Username = 'admin', PasswordHash = 'DzZJdzqzEh/VUTBsWiPw/zCllCRX8HXIaLNPUOhkyU2Y/gV+wHp1d93euzLzaVa7' WHERE Id = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // لا يوجد استعادة ضرورية
        }
    }
}
