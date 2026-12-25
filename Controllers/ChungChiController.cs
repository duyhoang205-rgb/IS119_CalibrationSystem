using System.Data;
using IS119_CalibrationSystem.Data;
using IS119_CalibrationSystem.Models;
using IS119_CalibrationSystem.Services;
using IS119_CalibrationSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace IS119_CalibrationSystem.Controllers;

[Authorize]
public class ChungChiController(ApplicationDbContext db, PdfStorage storage, IAuditLogService audit, UserManager<ApplicationUser> users) : Controller
{
    private bool Staff => User.IsInRole("Admin") || User.IsInRole("KyThuatVien");
    private IQueryable<CHUNGCHI> Query() => db.CHUNGCHI.Include(x => x.KetQua).ThenInclude(x => x.LichHieuChuan).ThenInclude(x => x.ThietBi);
    public async Task<IActionResult> Index(string? q)
    {
        var query = Query().AsNoTracking();
        if (!Staff) { var unit = (await users.GetUserAsync(User))?.MaDV; query = query.Where(x => x.KetQua.LichHieuChuan.ThietBi.MaDV == unit); }
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.SoChungChi.Contains(q) || x.KetQua.LichHieuChuan.MaTB.Contains(q));
        ViewData["Query"] = q; return View(await query.OrderByDescending(x => x.NgayCap).ToListAsync());
    }
    public async Task<IActionResult> Details(string id)
    {
        var entity = await Query().AsNoTracking().Include(x => x.KetQua.SuDungChuans).ThenInclude(x => x.ChuanDo).ThenInclude(x => x.NhaCungCap)
            .Include(x => x.KetQua.LichHieuChuan.NhanVien).Include(x => x.KetQua.LichHieuChuan.NhaCungCapThueNgoai)
            .Include(x => x.KetQua.LichHieuChuan.ChuKyHieuChuan).Include(x => x.KetQua.LichHieuChuan.ThietBi.DonVi)
            .FirstOrDefaultAsync(x => x.SoChungChi == id);
        if (entity is null) return NotFound();
        if (!await CanView(entity)) return Forbid();
        return View(entity);
    }
    [Authorize(Roles = "Admin,KyThuatVien")]
    public async Task<IActionResult> Create(string? maKQ)
    {
        var form = new ChungChiForm { SoChungChi = MaGenerator.Next("CC", await db.CHUNGCHI.Select(x => x.SoChungChi).ToListAsync()), MaKQ = maKQ ?? "" };
        if (maKQ is not null) form.HieuLucThang = await db.KETQUA.Where(x => x.MaKQ == maKQ).Select(x => (int?)x.LichHieuChuan.ChuKyHieuChuan.ChuKy).FirstOrDefaultAsync() ?? 12;
        await Lists(form); return View(form);
    }
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,KyThuatVien"), RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Create(ChungChiForm form)
    {
        string? saved = null;
        if (ModelState.IsValid)
        {
            try
            {
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var result = await db.KETQUA.Include(x => x.ChungChi).Include(x => x.LichHieuChuan).ThenInclude(x => x.ChuKyHieuChuan)
                    .FirstOrDefaultAsync(x => x.MaKQ == form.MaKQ) ?? throw new BusinessRuleException("Kết quả không tồn tại.");
                if (result.KetLuan != "Đạt") throw new BusinessRuleException("Chỉ cấp chứng chỉ cho kết quả Đạt.");
                if (result.ChungChi is not null || await db.CHUNGCHI.AnyAsync(x => x.SoChungChi == form.SoChungChi)) throw new BusinessRuleException("Kết quả đã có chứng chỉ hoặc số chứng chỉ bị trùng.");
                if (form.NgayCap.Date < result.NgayThucHien.Date || form.NgayCap.Date > DateTime.Today) throw new BusinessRuleException("Ngày cấp phải từ ngày thực hiện đến hôm nay.");
                if (form.HieuLucThang > result.LichHieuChuan.ChuKyHieuChuan.ChuKy) throw new BusinessRuleException("Hiệu lực chứng chỉ không được dài hơn chu kỳ của thiết bị.");
                saved = await storage.SaveAsync(form.TepPdf!, HttpContext.RequestAborted);
                var expiry = form.NgayCap.Date.AddMonths(form.HieuLucThang);
                db.CHUNGCHI.Add(new CHUNGCHI { SoChungChi = form.SoChungChi.Trim(), MaKQ = form.MaKQ, NgayCap = form.NgayCap.Date,
                    NgayHetHan = expiry, TepDinhKem = saved, TrangThai = expiry < DateTime.Today ? "Hết hiệu lực" : "Còn hiệu lực" });
                await db.SaveChangesAsync();
                await audit.LogAsync("CAP_CHUNGCHI", "CHUNGCHI", form.SoChungChi, $"Kết quả {form.MaKQ}, hạn {expiry:dd/MM/yyyy}");
                await transaction.CommitAsync();
                TempData["Success"] = "Đã cấp chứng chỉ và lưu tệp PDF."; return RedirectToAction(nameof(Details), new { id = form.SoChungChi });
            }
            catch (BusinessRuleException ex) { storage.Delete(saved); ModelState.AddModelError("", ex.Message); }
            catch (DbUpdateException) { storage.Delete(saved); ModelState.AddModelError("", "Dữ liệu đã thay đổi hoặc chứng chỉ bị trùng. Hãy tải lại trang."); }
            catch (IOException) { storage.Delete(saved); ModelState.AddModelError("", "Không thể lưu tệp PDF. Hãy kiểm tra quyền ghi và thử lại."); }
        }
        await Lists(form); return View(form);
    }
    public async Task<IActionResult> Tep(string id)
    {
        var entity = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.SoChungChi == id);
        if (entity is null) return NotFound();
        if (!await CanView(entity)) return Forbid();
        var path = storage.Resolve(entity.TepDinhKem);
        if (path is null || !System.IO.File.Exists(path)) return NotFound("Chứng chỉ chưa có tệp đính kèm.");
        return PhysicalFile(path, "application/pdf", $"ChungChi_{entity.SoChungChi}.pdf");
    }
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,KyThuatVien")]
    public async Task<IActionResult> ThuHoi(string id)
    {
        var entity = await db.CHUNGCHI.FindAsync(id); if (entity is null) return NotFound();
        entity.TrangThai = "Đã thu hồi"; await db.SaveChangesAsync(); await audit.LogAsync("THUHOI_CHUNGCHI", "CHUNGCHI", id);
        TempData["Success"] = "Đã thu hồi chứng chỉ; lịch sử truy xuất được giữ nguyên.";
        return RedirectToAction(nameof(Details), new { id });
    }
    private async Task<bool> CanView(CHUNGCHI entity) => Staff || (await users.GetUserAsync(User))?.MaDV == entity.KetQua.LichHieuChuan.ThietBi.MaDV;
    private async Task Lists(ChungChiForm form) => form.KetQuas = await db.KETQUA.AsNoTracking().Where(x => x.KetLuan == "Đạt" && x.ChungChi == null)
        .OrderBy(x => x.MaKQ).Select(x => new SelectListItem(x.MaKQ + " - " + x.LichHieuChuan.MaTB, x.MaKQ)).ToListAsync();
}
