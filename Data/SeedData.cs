using IS119_CalibrationSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IS119_CalibrationSystem.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services, string demoPassword)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        // Không để lại dữ liệu mẫu dở dang nếu tạo tài khoản lỗi.
        await using var transaction = await db.Database.BeginTransactionAsync();
        foreach (var role in new[] { "Admin", "KyThuatVien", "NguoiDung" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole(role)));
        }

        if (!await db.DONVI.AnyAsync(x => x.MaDV == "DV001"))
            db.DONVI.Add(new DONVI
            {
                MaDV = "DV001", TenDV = "Phòng thí nghiệm đo lường", NguoiPhuTrach = "Trần Duy Hoàng",
                SDT = "0900000001", Email = "phongdo@example.com", DiaChi = "TP. Hồ Chí Minh"
            });
        if (!await db.NHACUNGCAP.AnyAsync(x => x.MaNCC == "NCC001"))
            db.NHACUNGCAP.Add(new NHACUNGCAP
            {
                MaNCC = "NCC001", TenNCC = "Công ty thiết bị đo mẫu", SDT = "0900000002",
                Email = "nhacungcap@example.com", DiaChi = "TP. Hồ Chí Minh", TrangThai = "Hoạt động"
            });
        if (!await db.NHANVIEN.AnyAsync(x => x.MaNV == "NV001"))
            db.NHANVIEN.Add(new NHANVIEN
            {
                MaNV = "NV001", HoTen = "Trần Duy Hoàng", ChucVu = "Quản trị viên", Email = "admin@example.com"
            });
        if (!await db.NHANVIEN.AnyAsync(x => x.MaNV == "NV002"))
            db.NHANVIEN.Add(new NHANVIEN
            {
                MaNV = "NV002", HoTen = "Phạm Hữu Nhân", ChucVu = "Kỹ thuật viên", Email = "ktv@example.com"
            });
        await db.SaveChangesAsync();

        if (!await db.CHUANDO.AnyAsync(x => x.MaChuan == "CD001"))
            db.CHUANDO.Add(new CHUANDO
            {
                MaChuan = "CD001", TenChuan = "Bộ quả cân chuẩn", PhamViDo = "1 g - 1 kg",
                NgayHetHanHL = DateTime.Today.AddYears(1), TrangThai = "Khả dụng", MaNCC = "NCC001"
            });
        if (!await db.THIETBI.AnyAsync(x => x.MaTB == "TB001"))
            db.THIETBI.Add(new THIETBI
            {
                MaTB = "TB001", TenTB = "Cân điện tử phòng thí nghiệm", Model = "BAL-1000",
                SoSerial = "DEMO-0001", MaQR = "IS119-TB001", TrangThai = "Đang sử dụng",
                MaDV = "DV001", MaNCC = "NCC001"
            });
        await db.SaveChangesAsync();

        foreach (var loaiCongViec in new[] { "Hiệu chuẩn", "Kiểm định" })
        {
            if (!await db.CHUKYHIEUCHUAN.AnyAsync(x => x.MaTB == "TB001" && x.LoaiCongViec == loaiCongViec))
                db.CHUKYHIEUCHUAN.Add(new CHUKYHIEUCHUAN
                {
                    MaTB = "TB001", LoaiCongViec = loaiCongViec, ChuKy = 12
                });
        }
        await db.SaveChangesAsync();

        if (!await db.LICHHIEUCHUAN.AnyAsync(x => x.MaLich == "LHC001"))
            db.LICHHIEUCHUAN.Add(new LICHHIEUCHUAN
            {
                MaLich = "LHC001", MaTB = "TB001", LoaiCongViec = "Hiệu chuẩn",
                NgayDuKien = DateTime.Today.AddDays(7), TrangThai = "Chờ thực hiện", MaNV = "NV002"
            });
        if (!await db.LICHHIEUCHUAN.AnyAsync(x => x.MaLich == "LHC002"))
            db.LICHHIEUCHUAN.Add(new LICHHIEUCHUAN
            {
                MaLich = "LHC002", MaTB = "TB001", LoaiCongViec = "Kiểm định",
                NgayDuKien = DateTime.Today.AddDays(14), TrangThai = "Chờ thực hiện", MaNCC_ThueNgoai = "NCC001"
            });
        await db.SaveChangesAsync();

        await CreateUserAsync(userManager, "admin@example.com", "Admin", "NV001", null, demoPassword);
        await CreateUserAsync(userManager, "ktv@example.com", "KyThuatVien", "NV002", null, demoPassword);
        await CreateUserAsync(userManager, "user@example.com", "NguoiDung", null, "DV001", demoPassword);
        await SeedDemoData.PopulateAsync(db, services);
        await transaction.CommitAsync();
    }

    private static async Task CreateUserAsync(UserManager<ApplicationUser> manager, string email,
        string role, string? maNV, string? maDV, string password)
    {
        var user = await manager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email, Email = email, EmailConfirmed = true, MaNV = maNV, MaDV = maDV
            };
            EnsureSucceeded(await manager.CreateAsync(user, password));
        }

        // Không đặt lại mật khẩu hoặc sửa liên kết tài khoản đã tồn tại.
        if (!await manager.IsInRoleAsync(user, role))
            EnsureSucceeded(await manager.AddToRoleAsync(user, role));
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("Không thể seed Identity: " +
                string.Join("; ", result.Errors.Select(x => x.Description)));
    }
}
