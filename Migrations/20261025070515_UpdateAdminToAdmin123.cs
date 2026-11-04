using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SimpleAccountingAppNew.Migrations
{
    /// <inheritdoc />
    public partial class UpdateAdminToAdmin123 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // استخدام القيم الصحيحة من DatabaseSeeder
            // admin / admin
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
