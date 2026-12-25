using System.Data;
using IS119_CalibrationSystem.Data;
using IS119_CalibrationSystem.Models;
using IS119_CalibrationSystem.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IS119_CalibrationSystem.Services;

public class BusinessRuleException(string message) : Exception(message);

public class CalibrationWorkflow(ApplicationDbContext db, IAuditLogService audit)
{
    public static readonly string[] CongViecs = ["Hiệu chuẩn", "Kiểm định"];
    public IQueryable<NHANVIEN> KyThuatViens => db.NHANVIEN.Where(x => x.ChucVu == "Kỹ thuật viên"
        || x.TaiKhoans.Any(u => db.UserRoles.Any(ur => ur.UserId == u.Id
            && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == "KyThuatVien"))));

    public async Task SaveLichAsync(LichForm form, bool edit)
    {
        form.MaNV = string.IsNullOrWhiteSpace(form.MaNV) ? null : form.MaNV.Trim();
        form.MaNCC_ThueNgoai = string.IsNullOrWhiteSpace(form.MaNCC_ThueNgoai) ? null : form.MaNCC_ThueNgoai.Trim();
        if ((form.MaNV is null) == (form.MaNCC_ThueNgoai is null))
            throw new BusinessRuleException("Chỉ chọn một kỹ thuật viên hoặc một nhà cung cấp thuê ngoài.");
        if (!CongViecs.Contains(form.LoaiCongViec) || form.ChuKy is < 1 or > 120)
            throw new BusinessRuleException("Loại công việc hoặc chu kỳ không hợp lệ.");
        if (form.NgayDuKien.Date < DateTime.Today)
            throw new BusinessRuleException("Ngày dự kiến không được ở quá khứ.");
        if (!await db.THIETBI.AnyAsync(x => x.MaTB == form.MaTB && x.TrangThai != "Đã thanh lý" && x.TrangThai != "Ngừng sử dụng"))
            throw new BusinessRuleException("Thiết bị không tồn tại hoặc đã ngừng sử dụng/thanh lý.");
        if (form.MaNV is not null && !await KyThuatViens.AnyAsync(x => x.MaNV == form.MaNV))
            throw new BusinessRuleException("Nhân viên được chọn phải là kỹ thuật viên.");
        if (form.MaNCC_ThueNgoai is not null && !await db.NHACUNGCAP.AnyAsync(x => x.MaNCC == form.MaNCC_ThueNgoai && x.TrangThai == "Hoạt động"))
            throw new BusinessRuleException("Nhà cung cấp phải đang hoạt động.");
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var entity = await db.LICHHIEUCHUAN.Include(x => x.KetQua).FirstOrDefaultAsync(x => x.MaLich == form.MaLich);
        if (edit && entity is null) throw new BusinessRuleException("Lịch không còn tồn tại.");
        if (!edit && entity is not null) throw new BusinessRuleException("Mã lịch đã tồn tại.");
        if (entity?.KetQua is not null) throw new BusinessRuleException("Lịch đã có kết quả, không thể sửa.");
        if (await db.LICHHIEUCHUAN.AnyAsync(x => x.MaTB == form.MaTB && x.LoaiCongViec == form.LoaiCongViec
            && x.NgayDuKien == form.NgayDuKien.Date && x.MaLich != form.MaLich))
            throw new BusinessRuleException("Thiết bị đã có lịch cùng loại công việc trong ngày này.");
        var cycle = await db.CHUKYHIEUCHUAN.FindAsync(form.MaTB, form.LoaiCongViec);
        if (cycle is null)
        {
            db.CHUKYHIEUCHUAN.Add(new CHUKYHIEUCHUAN { MaTB = form.MaTB, LoaiCongViec = form.LoaiCongViec, ChuKy = form.ChuKy });
            await db.SaveChangesAsync();
        }
        else if (cycle.ChuKy != form.ChuKy)
            throw new BusinessRuleException($"Chu kỳ đã khai báo là {cycle.ChuKy} tháng. Hãy dùng đúng chu kỳ hoặc sửa tại trang Chu kỳ.");
        if (entity is null) { entity = new LICHHIEUCHUAN { MaLich = form.MaLich.Trim() }; db.Add(entity); }
        entity.MaTB = form.MaTB; entity.LoaiCongViec = form.LoaiCongViec;
        entity.NgayDuKien = form.NgayDuKien.Date; entity.MaNV = form.MaNV; entity.MaNCC_ThueNgoai = form.MaNCC_ThueNgoai;
        entity.TrangThai = "Chờ thực hiện";
        await db.SaveChangesAsync();
        await audit.LogAsync(edit ? "SUA" : "THEM", "LICHHIEUCHUAN", entity.MaLich, $"{entity.LoaiCongViec} {entity.MaTB}, ngày {entity.NgayDuKien:dd/MM/yyyy}");
        await transaction.CommitAsync();
    }

    public async Task SaveKetQuaAsync(KetQuaForm form, bool edit)
    {
        if (form.NgayThucHien.Date > DateTime.Today || form.NgayThucHien == default)
            throw new BusinessRuleException("Ngày thực hiện phải hợp lệ và không ở tương lai.");
        if (form.GioiHanSaiSo <= 0) throw new BusinessRuleException("Ngưỡng sai số phải lớn hơn 0.");
        var codes = form.MaChuans.Distinct().ToArray();
        if (codes.Length == 0) throw new BusinessRuleException("Chọn ít nhất một chuẩn tham chiếu.");
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var lich = await db.LICHHIEUCHUAN.Include(x => x.KetQua).Include(x => x.ThietBi)
            .FirstOrDefaultAsync(x => x.MaLich == form.MaLich)
            ?? throw new BusinessRuleException("Lịch không tồn tại.");
        if (lich.TrangThai == "Đã hủy" || lich.ThietBi.TrangThai is "Đã thanh lý" or "Ngừng sử dụng")
            throw new BusinessRuleException("Lịch đã hủy hoặc thiết bị đã ngừng sử dụng/thanh lý.");
        var entity = await db.KETQUA.Include(x => x.ChungChi).Include(x => x.SuDungChuans)
            .FirstOrDefaultAsync(x => x.MaKQ == form.MaKQ);
        if (!edit && entity is not null) throw new BusinessRuleException("Mã kết quả đã tồn tại.");
        if (edit && (entity is null || entity.MaLich != form.MaLich)) throw new BusinessRuleException("Không thể đổi lịch của kết quả.");
        if (entity?.ChungChi is not null) throw new BusinessRuleException("Kết quả đã được cấp chứng chỉ, không thể sửa.");
        if (lich.KetQua is not null && lich.KetQua.MaKQ != form.MaKQ)
            throw new BusinessRuleException("Lịch này đã có kết quả.");
        var chuans = await db.CHUANDO.Where(x => codes.Contains(x.MaChuan)).ToListAsync();
        if (chuans.Count != codes.Length || chuans.Any(x => x.TrangThai != "Khả dụng"
            || x.NgayHetHanHL.Date < DateTime.Today || x.NgayHetHanHL.Date < form.NgayThucHien.Date))
            throw new BusinessRuleException("Chuẩn không tồn tại, đã hết hạn hoặc không khả dụng.");
        if (entity is null) { entity = new KETQUA { MaKQ = form.MaKQ.Trim(), MaLich = form.MaLich }; db.Add(entity); }
        else { db.SUDUNGCHUAN.RemoveRange(entity.SuDungChuans); await db.SaveChangesAsync(); }
        entity.NgayThucHien = form.NgayThucHien.Date; entity.GiaTriDo = form.GiaTriDo;
        entity.SaiSo = form.SaiSo; entity.GioiHanSaiSo = form.GioiHanSaiSo;
        entity.KetLuan = Math.Abs(form.SaiSo) <= form.GioiHanSaiSo ? "Đạt" : "Không đạt";
        foreach (var code in codes) db.SUDUNGCHUAN.Add(new SUDUNGCHUAN { MaKQ = entity.MaKQ, MaChuan = code, GhiChu = form.GhiChu });
        lich.TrangThai = "Đã hoàn thành";
        await db.SaveChangesAsync();
        await audit.LogAsync(edit ? "SUA" : "THEM", "KETQUA", entity.MaKQ,
            $"Lịch {entity.MaLich}: sai số {entity.SaiSo}, giới hạn {entity.GioiHanSaiSo}, {entity.KetLuan}");
        await transaction.CommitAsync();
    }
}
