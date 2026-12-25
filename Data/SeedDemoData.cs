using System.Text;
using IS119_CalibrationSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace IS119_CalibrationSystem.Data;

// Mã cố định và chỉ thêm bản ghi thiếu, không đặt lại dữ liệu đã được người dùng sửa.
public static class SeedDemoData
{
    public static async Task PopulateAsync(ApplicationDbContext db, IServiceProvider services)
    {
        var today = DateTime.Today;
        string[] units = ["Phòng thí nghiệm đo lường", "Xưởng cơ khí chính xác", "Phòng quản lý chất lượng", "Trung tâm kiểm nghiệm vật liệu", "Phòng nghiên cứu điện tử"];
        string[] people = ["Trần Duy Hoàng", "Phạm Hữu Nhân", "Nguyễn Minh Anh", "Lê Thị Thanh", "Võ Quốc Bảo", "Đặng Ngọc Lan"];
        for (var i = 2; i <= 5; i++)
        {
            var code = $"DV{i:000}";
            await Ensure(db.DONVI, [code], () => new DONVI { MaDV = code, TenDV = units[i - 1], NguoiPhuTrach = people[i - 1],
                SDT = $"09012345{i:00}", Email = $"donvi{i}@example.com", DiaChi = $"{i * 12} Nguyễn Văn Linh, TP. Hồ Chí Minh" });
        }
        string[] suppliers = ["", "", "Công ty đo lường An Phát (mẫu)", "Trung tâm hiệu chuẩn Việt Khoa (mẫu)", "Công ty kỹ thuật Minh Tâm (mẫu)"];
        for (var i = 2; i <= 4; i++)
        {
            var code = $"NCC{i:000}";
            await Ensure(db.NHACUNGCAP, [code], () => new NHACUNGCAP { MaNCC = code, TenNCC = suppliers[i], SDT = $"02812345{i:00}",
                Email = $"nhacungcap{i}@example.com", DiaChi = $"{i * 18} Điện Biên Phủ, TP. Hồ Chí Minh", TrangThai = "Hoạt động" });
        }
        for (var i = 3; i <= 6; i++)
        {
            var code = $"NV{i:000}";
            await Ensure(db.NHANVIEN, [code], () => new NHANVIEN { MaNV = code, HoTen = people[i - 1],
                ChucVu = i == 6 ? "Chuyên viên chất lượng" : "Kỹ thuật viên", Email = $"nhanvien{i}@example.com" });
        }
        await db.SaveChangesAsync();
        string[] deviceNames = ["Cân phân tích", "Thước cặp điện tử", "Đồng hồ so", "Áp kế tiêu chuẩn", "Nhiệt kế điện tử", "Đồng hồ vạn năng", "Máy đo độ ẩm", "Panme điện tử"];
        string[] standardNames = ["Bộ quả cân cấp F1", "Bộ căn mẫu cấp 1", "Nguồn áp suất chuẩn", "Nhiệt kế điện trở chuẩn", "Bộ điện trở chuẩn", "Ẩm kế chuẩn", "Khối chuẩn chiều dài", "Nguồn điện áp chuẩn"];
        string[] ranges = ["1 g - 1 kg", "0 - 100 mm", "0 - 10 bar", "-20 - 150 °C", "1 Ω - 1 MΩ", "10 - 95 %RH", "0 - 150 mm", "0 - 30 V"];
        for (var i = 2; i <= 16; i++)
        {
            var code = $"TB{i:000}";
            await Ensure(db.THIETBI, [code], () => new THIETBI { MaTB = code, TenTB = deviceNames[(i - 2) % 8] + $" số {(i - 2) / 8 + 1}",
                Model = $"CAL-{(i - 2) % 8 + 1:00}", SoSerial = $"VN-2026-{i:0000}", MaQR = $"IS119-{code}", MaDV = $"DV{(i - 1) % 5 + 1:000}",
                MaNCC = $"NCC{(i - 1) % 4 + 1:000}", TrangThai = i == 16 ? "Đã thanh lý" : i == 15 ? "Đang bảo trì" : "Đang sử dụng" });
        }
        for (var i = 2; i <= 8; i++)
        {
            var code = $"CD{i:000}";
            var days = i switch { 5 => 15, 6 => 30, 7 => -5, 8 => 5, _ => 365 };
            await Ensure(db.CHUANDO, [code], () => new CHUANDO { MaChuan = code, TenChuan = standardNames[i - 1], PhamViDo = ranges[i - 1],
                NgayHetHanHL = today.AddDays(days), TrangThai = i == 8 ? "Ngừng sử dụng" : "Khả dụng", MaNCC = $"NCC{(i - 1) % 4 + 1:000}" });
        }
        await db.SaveChangesAsync();
        for (var i = 2; i <= 16; i++)
        {
            var code = $"TB{i:000}";
            await Ensure(db.CHUKYHIEUCHUAN, [code, "Hiệu chuẩn"], () => new CHUKYHIEUCHUAN { MaTB = code, LoaiCongViec = "Hiệu chuẩn", ChuKy = 12 });
        }
        await Ensure(db.CHUKYHIEUCHUAN, ["TB002", "Kiểm định"], () => new CHUKYHIEUCHUAN { MaTB = "TB002", LoaiCongViec = "Kiểm định", ChuKy = 6 });
        await db.SaveChangesAsync();
        for (var i = 3; i <= 24; i++)
        {
            var code = $"LHC{i:000}";
            await Ensure(db.LICHHIEUCHUAN, [code], () => new LICHHIEUCHUAN { MaLich = code, MaTB = $"TB{(i - 3) % 13 + 2:000}",
                LoaiCongViec = "Hiệu chuẩn", NgayDuKien = i <= 18 ? today.AddDays(-45 - (i - 3) * 7) : today.AddDays((i - 18) * 5),
                TrangThai = i <= 18 ? "Đã hoàn thành" : "Chờ thực hiện", MaNV = i % 2 == 1 ? "NV002" : null, MaNCC_ThueNgoai = i % 2 == 0 ? "NCC002" : null });
        }
        await db.SaveChangesAsync();
        for (var i = 1; i <= 16; i++)
        {
            var code = $"KQ{i:000}";
            var schedule = await db.LICHHIEUCHUAN.FindAsync($"LHC{i + 2:000}");
            // Giữ quan hệ đã tồn tại nếu database có dữ liệu tự nhập với cùng mã.
            if (!await db.KETQUA.AnyAsync(x => x.MaLich == schedule!.MaLich))
                await Ensure(db.KETQUA, [code], () => new KETQUA { MaKQ = code, MaLich = schedule!.MaLich, NgayThucHien = schedule.NgayDuKien,
                    GiaTriDo = 100 + i * 0.1m, SaiSo = i <= 10 ? i * 0.01m : i * 0.1m, GioiHanSaiSo = 0.5m, KetLuan = i <= 10 ? "Đạt" : "Không đạt" });
        }
        await db.SaveChangesAsync();
        for (var i = 1; i <= 16; i++)
        {
            var code = $"KQ{i:000}";
            if (await db.KETQUA.FindAsync(code) is null) continue;
            await Ensure(db.SUDUNGCHUAN, [code, "CD001"], () => new SUDUNGCHUAN { MaKQ = code, MaChuan = "CD001", GhiChu = "Tham chiếu chuẩn tại phòng đo; dữ liệu minh họa." });
            if (i <= 4) await Ensure(db.SUDUNGCHUAN, [code, "CD002"], () => new SUDUNGCHUAN { MaKQ = code, MaChuan = "CD002", GhiChu = "Đối chiếu bổ sung; dữ liệu minh họa." });
        }
        await db.SaveChangesAsync();
        var env = services.GetRequiredService<IWebHostEnvironment>();
        for (var i = 1; i <= 10; i++)
        {
            var code = $"CC{i:000}";
            var result = await db.KETQUA.FindAsync($"KQ{i:000}");
            if (result is null || result.KetLuan != "Đạt") continue;
            var existing = await db.CHUNGCHI.FindAsync(code);
            if (existing is null && !await db.CHUNGCHI.AnyAsync(x => x.MaKQ == result.MaKQ))
            {
                var expiry = result.NgayThucHien.AddMonths(i <= 5 ? 3 : 1);
                db.CHUNGCHI.Add(new CHUNGCHI { SoChungChi = code, MaKQ = result.MaKQ, NgayCap = result.NgayThucHien,
                    NgayHetHan = expiry, TrangThai = expiry < today ? "Hết hiệu lực" : "Còn hiệu lực", TepDinhKem = $"/uploads/chungchi/demo-{code}.pdf" });
                var path = Path.Combine(env.WebRootPath, "uploads", "chungchi", $"demo-{code}.pdf");
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                if (!File.Exists(path)) await File.WriteAllBytesAsync(path, DemoPdf(code, result.MaKQ));
            }
        }
        await db.SaveChangesAsync();
        for (var i = 1; i <= 12; i++)
        {
            var code = $"CBD{i:000}";
            await Ensure(db.CANHBAO, [code], () => new CANHBAO { MaCB = code, LoaiCanhBao = "Kiểm tra hồ sơ hiệu chuẩn (mẫu)",
                NgayDenHan = today.AddDays(i - 4), MucDo = i <= 4 ? "Cao" : "Trung bình", TrangThaiXuLy = i <= 2 ? "Đã xử lý" : "Chưa xử lý", MaNV = "NV002",
                MaTB = i <= 4 ? $"TB{i:000}" : null, MaChuan = i is >= 5 and <= 8 ? $"CD{i - 4:000}" : null, SoChungChi = i >= 9 ? $"CC{i - 8:000}" : null });
        }
        await db.SaveChangesAsync();
    }

    private static async Task Ensure<T>(DbSet<T> set, object[] key, Func<T> create) where T : class
    { if (await set.FindAsync(key) is null) set.Add(create()); }

    private static byte[] DemoPdf(string certificate, string result)
    {
        var content = $"BT /F1 18 Tf 55 760 Td (IS119 DEMO CERTIFICATE) Tj 0 -35 Td /F1 12 Tf (Certificate: {certificate}) Tj 0 -25 Td (Result: {result}) Tj 0 -35 Td (DEMO DATA - NOT A REAL CALIBRATION CERTIFICATE) Tj ET";
        var objects = new[] { "<< /Type /Catalog /Pages 2 0 R >>", "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>", $"<< /Length {Encoding.ASCII.GetByteCount(content)} >>\nstream\n{content}\nendstream" };
        var pdf = new StringBuilder("%PDF-1.4\n"); var offsets = new List<int>();
        for (var i = 0; i < objects.Length; i++) { offsets.Add(Encoding.ASCII.GetByteCount(pdf.ToString())); pdf.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n"); }
        var xref = Encoding.ASCII.GetByteCount(pdf.ToString()); pdf.Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets) pdf.Append($"{offset:0000000000} 00000 n \n");
        pdf.Append($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }
}
