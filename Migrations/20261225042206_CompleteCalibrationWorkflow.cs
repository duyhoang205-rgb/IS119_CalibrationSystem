using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IS119_CalibrationSystem.Migrations
{
    /// <inheritdoc />
    public partial class CompleteCalibrationWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LICHHIEUCHUAN_MaTB_LoaiCongViec",
                table: "LICHHIEUCHUAN");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LICHHIEUCHUAN_NguoiThucHien",
                table: "LICHHIEUCHUAN");

            migrationBuilder.AddColumn<decimal>(
                name: "GioiHanSaiSo",
                table: "KETQUA",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 0.5m);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailDaGuiLuc",
                table: "CANHBAO",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailLanThuCuoi",
                table: "CANHBAO",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailLoi",
                table: "CANHBAO",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LICHHIEUCHUAN_MaTB_LoaiCongViec_NgayDuKien",
                table: "LICHHIEUCHUAN",
                columns: new[] { "MaTB", "LoaiCongViec", "NgayDuKien" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_LICHHIEUCHUAN_NguoiThucHien",
                table: "LICHHIEUCHUAN",
                sql: "([MaNV] IS NOT NULL AND [MaNCC_ThueNgoai] IS NULL) OR ([MaNV] IS NULL AND [MaNCC_ThueNgoai] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CHUKYHIEUCHUAN_ChuKy",
                table: "CHUKYHIEUCHUAN",
                sql: "[ChuKy] BETWEEN 1 AND 120");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LICHHIEUCHUAN_MaTB_LoaiCongViec_NgayDuKien",
                table: "LICHHIEUCHUAN");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LICHHIEUCHUAN_NguoiThucHien",
                table: "LICHHIEUCHUAN");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CHUKYHIEUCHUAN_ChuKy",
                table: "CHUKYHIEUCHUAN");

            migrationBuilder.DropColumn(
                name: "GioiHanSaiSo",
                table: "KETQUA");

            migrationBuilder.DropColumn(
                name: "EmailDaGuiLuc",
                table: "CANHBAO");

            migrationBuilder.DropColumn(
                name: "EmailLanThuCuoi",
                table: "CANHBAO");

            migrationBuilder.DropColumn(
                name: "EmailLoi",
                table: "CANHBAO");

            migrationBuilder.CreateIndex(
                name: "IX_LICHHIEUCHUAN_MaTB_LoaiCongViec",
                table: "LICHHIEUCHUAN",
                columns: new[] { "MaTB", "LoaiCongViec" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_LICHHIEUCHUAN_NguoiThucHien",
                table: "LICHHIEUCHUAN",
                sql: "[MaNV] IS NOT NULL OR [MaNCC_ThueNgoai] IS NOT NULL");
        }
    }
}
