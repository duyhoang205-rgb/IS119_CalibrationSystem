using IS119_CalibrationSystem.Data;
using IS119_CalibrationSystem.Models;
using IS119_CalibrationSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace IS119_CalibrationSystem.Controllers;

// Admin và Kỹ thuật viên xem, lọc, xử lý và đóng cảnh báo. Chỉ Admin được xóa.
[Authorize(Roles = "Admin,KyThuatVien")]
public class CanhBaoController(ApplicationDbContext db, IAuditLogService audit,
    UserManager<ApplicationUser> users) : Controller
{
    public static readonly string[] TrangThais = ["Chưa xử lý", "Đang xử lý", "Đã xử lý"];
    public static readonly string[] MucDos = ["Cao", "Trung bình", "Thấp"];
    private const string ChuaXuLy = "Chưa xử lý";
    private const string DaXuLy = "Đã xử lý";
    private const int SoDongToiDa = 200;

    // ---------- Danh sách ----------
    public async Task<IActionResult> Index(string? q, string? trangThai, string? mucDo, string? doiTuong, bool quaHan = false)
    {
        var today = DateTime.Today;
        var query = db.CANHBAO.AsNoTracking()
            .Include(x => x.ThietBi).Include(x => x.ChuanDo).Include(x => x.ChungChi).Include(x => x.NhanVien)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(x => x.MaCB.Contains(q) || x.LoaiCanhBao.Contains(q)
                || (x.MaTB ?? "").Contains(q) || (x.MaChuan ?? "").Contains(q) || (x.SoChungChi ?? "").Contains(q));
        }
        if (!string.IsNullOrWhiteSpace(trangThai)) query = query.Where(x => x.TrangThaiXuLy == trangThai);
        if (!string.IsNullOrWhiteSpace(mucDo)) query = query.Where(x => x.MucDo == mucDo);
        if (doiTuong == "ThietBi") query = query.Where(x => x.MaTB != null);
        else if (doiTuong == "ChuanDo") query = query.Where(x => x.MaChuan != null);
        else if (doiTuong == "ChungChi") query = query.Where(x => x.SoChungChi != null);
        if (quaHan) query = query.Where(x => x.NgayDenHan < today && x.TrangThaiXuLy != DaXuLy);

        var total = await query.CountAsync();
        // Cảnh báo chưa xử lý nổi lên trước, trong đó cái đến hạn sớm nhất ở trên cùng.
        var rows = await query.OrderBy(x => x.TrangThaiXuLy == DaXuLy).ThenBy(x => x.NgayDenHan)
            .Take(SoDongToiDa).ToListAsync();

        // Số liệu tổng, không phụ thuộc bộ lọc.
        ViewBag.SoChuaXuLy = await db.CANHBAO.CountAsync(x => x.TrangThaiXuLy == ChuaXuLy);
        ViewBag.SoDangXuLy = await db.CANHBAO.CountAsync(x => x.TrangThaiXuLy == "Đang xử lý");
        ViewBag.SoDaXuLy = await db.CANHBAO.CountAsync(x => x.TrangThaiXuLy == DaXuLy);
        ViewBag.SoQuaHan = await db.CANHBAO.CountAsync(x => x.NgayDenHan < today && x.TrangThaiXuLy != DaXuLy);

        var mucDoTrongDb = await db.CANHBAO.Select(x => x.MucDo).Distinct().ToListAsync();
        ViewBag.MucDos = MucDos.Union(mucDoTrongDb).ToList();
        ViewBag.TrangThais = TrangThais;
        ViewBag.Total = total;
        ViewBag.SoDongToiDa = SoDongToiDa;
        ViewData["Query"] = q;
        ViewData["TrangThai"] = trangThai;
        ViewData["MucDo"] = mucDo;
        ViewData["DoiTuong"] = doiTuong;
        ViewData["QuaHan"] = quaHan;
        return View(rows);
    }

    // ---------- Chi tiết + xử lý ----------
    public async Task<IActionResult> Details(string? id)
    {
        if (id is null) return NotFound();
        var model = await db.CANHBAO.AsNoTracking()
            .Include(x => x.ThietBi).Include(x => x.ChuanDo).Include(x => x.ChungChi).Include(x => x.NhanVien)
            .FirstOrDefaultAsync(x => x.MaCB == id);
        if (model is null) return NotFound();

        // Lịch sử xử lý lấy từ nhật ký hệ thống (có cả ghi chú của người xử lý).
        ViewBag.LichSu = await db.NHATKYHEHTHONG.AsNoTracking().Include(x => x.TaiKhoan)
            .Where(x => x.TenBang == "CANHBAO" && x.MaDoiTuong == id)
            .OrderByDescending(x => x.ThoiGian).Take(20).ToListAsync();
        ViewBag.TrangThais = TrangThais;
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XuLy(string id, string trangThai, string? ghiChu, string? returnTo)
    {
        if (!TrangThais.Contains(trangThai)) return BadRequest();
        var entity = await db.CANHBAO.FirstOrDefaultAsync(x => x.MaCB == id);
        if (entity is null) return NotFound();

        ghiChu = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim();
        if (ghiChu is { Length: > 500 }) ghiChu = ghiChu[..500];

        var cu = entity.TrangThaiXuLy;
        if (cu == trangThai && ghiChu is null)
        {
            TempData["Error"] = "Trạng thái không thay đổi.";
            return Quay(id, returnTo);
        }

        entity.TrangThaiXuLy = trangThai;
        // Ghi nhận người đang xử lý (quan hệ NHANVIEN 1 - N CANHBAO).
        var nguoiXuLy = (await users.GetUserAsync(User))?.MaNV;
        if (trangThai != ChuaXuLy && nguoiXuLy is not null) entity.MaNV = nguoiXuLy;
        await db.SaveChangesAsync();

        var noiDung = $"Cảnh báo {id}: {cu} -> {trangThai}" + (ghiChu is null ? "" : $". Ghi chú: {ghiChu}");
        await audit.LogAsync(trangThai == DaXuLy ? "DONG_CANHBAO" : "XULY_CANHBAO", "CANHBAO", id, noiDung);
        TempData["Success"] = trangThai == DaXuLy ? $"Đã đóng cảnh báo {id}." : $"Đã cập nhật cảnh báo {id}: {trangThai}.";
        return Quay(id, returnTo);
    }

    // ---------- Tạo thủ công (Admin), dùng khi cần ghi nhận cảnh báo ngoài tác vụ tự động ----------
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        var model = new CANHBAO
        {
            MaCB = MaGenerator.Next("CB", await db.CANHBAO.Select(x => x.MaCB).ToListAsync()),
            NgayDenHan = DateTime.Today.AddDays(30),
            MucDo = "Trung bình"
        };
        await LoadListsAsync();
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([Bind("MaCB,LoaiCanhBao,NgayDenHan,MucDo")] CANHBAO model,
        string doiTuong, string? maTB, string? maChuan, string? soChungChi)
    {
        // Các trường này không nhập trên form; bỏ lỗi "required" tự sinh của kiểu non-nullable.
        foreach (var key in new[] { nameof(CANHBAO.MaNV), nameof(CANHBAO.NhanVien), nameof(CANHBAO.ThietBi),
                     nameof(CANHBAO.ChuanDo), nameof(CANHBAO.ChungChi) })
            ModelState.Remove(key);

        model.MaCB = model.MaCB?.Trim() ?? string.Empty;
        model.TrangThaiXuLy = ChuaXuLy;
        if (await db.CANHBAO.AnyAsync(x => x.MaCB == model.MaCB))
            ModelState.AddModelError(nameof(model.MaCB), "Mã cảnh báo đã tồn tại.");
        if (model.NgayDenHan == default)
            ModelState.AddModelError(nameof(model.NgayDenHan), "Vui lòng chọn ngày đến hạn.");
        if (!MucDos.Contains(model.MucDo))
            ModelState.AddModelError(nameof(model.MucDo), "Mức độ không hợp lệ.");

        // Mỗi cảnh báo gắn với đúng một đối tượng (khớp CHECK trong CSDL).
        model.MaTB = model.MaChuan = model.SoChungChi = null;
        switch (doiTuong)
        {
            case "ThietBi":
                if (string.IsNullOrWhiteSpace(maTB) || !await db.THIETBI.AnyAsync(x => x.MaTB == maTB))
                    ModelState.AddModelError("maTB", "Hãy chọn thiết bị hợp lệ.");
                else model.MaTB = maTB;
                break;
            case "ChuanDo":
                if (string.IsNullOrWhiteSpace(maChuan) || !await db.CHUANDO.AnyAsync(x => x.MaChuan == maChuan))
                    ModelState.AddModelError("maChuan", "Hãy chọn chuẩn đo hợp lệ.");
                else model.MaChuan = maChuan;
                break;
            case "ChungChi":
                if (string.IsNullOrWhiteSpace(soChungChi) || !await db.CHUNGCHI.AnyAsync(x => x.SoChungChi == soChungChi))
                    ModelState.AddModelError("soChungChi", "Hãy chọn chứng chỉ hợp lệ.");
                else model.SoChungChi = soChungChi;
                break;
            default:
                ModelState.AddModelError(string.Empty, "Hãy chọn đối tượng của cảnh báo.");
                break;
        }

        var nguoiXuLy = (await users.GetUserAsync(User))?.MaNV;
        if (nguoiXuLy is null)
            ModelState.AddModelError(string.Empty, "Tài khoản của bạn chưa gắn với nhân viên nên không thể tạo cảnh báo.");
        else model.MaNV = nguoiXuLy;

        if (!ModelState.IsValid)
        {
            ViewData["DoiTuong"] = doiTuong;
            await LoadListsAsync();
            return View(model);
        }

        db.CANHBAO.Add(model);
        await db.SaveChangesAsync();
        await audit.LogAsync("THEM", "CANHBAO", model.MaCB, $"Tạo cảnh báo {model.LoaiCanhBao} (mức độ {model.MucDo})");
        TempData["Success"] = $"Đã tạo cảnh báo {model.MaCB}.";
        return RedirectToAction(nameof(Details), new { id = model.MaCB });
    }

    // ---------- Xóa (Admin) ----------
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(string id)
    {
        var entity = await db.CANHBAO.FirstOrDefaultAsync(x => x.MaCB == id);
        if (entity is null) return NotFound();

        db.CANHBAO.Remove(entity);
        await db.SaveChangesAsync();
        await audit.LogAsync("XOA", "CANHBAO", id, $"Xóa cảnh báo {entity.LoaiCanhBao}");
        TempData["Success"] = $"Đã xóa cảnh báo {id}.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Quay(string id, string? returnTo) =>
        returnTo == "index" ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });

    private async Task LoadListsAsync()
    {
        var thietBis = await db.THIETBI.AsNoTracking().OrderBy(x => x.MaTB)
            .Select(x => new { x.MaTB, Ten = x.MaTB + " - " + x.TenTB }).ToListAsync();
        var chuans = await db.CHUANDO.AsNoTracking().OrderBy(x => x.MaChuan)
            .Select(x => new { x.MaChuan, Ten = x.MaChuan + " - " + x.TenChuan }).ToListAsync();
        var chungChis = await db.CHUNGCHI.AsNoTracking().OrderBy(x => x.SoChungChi)
            .Select(x => new { x.SoChungChi, Ten = x.SoChungChi }).ToListAsync();
        ViewBag.ThietBis = new SelectList(thietBis, "MaTB", "Ten");
        ViewBag.ChuanDos = new SelectList(chuans, "MaChuan", "Ten");
        ViewBag.ChungChis = new SelectList(chungChis, "SoChungChi", "Ten");
        ViewBag.MucDos = MucDos;
    }
}
