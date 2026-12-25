using IS119_CalibrationSystem.Data;
using IS119_CalibrationSystem.Services;
using IS119_CalibrationSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace IS119_CalibrationSystem.Controllers;

[Authorize(Roles = "Admin,KyThuatVien")]
public class LichHieuChuanController(ApplicationDbContext db, CalibrationWorkflow workflow, IAuditLogService audit) : Controller
{
    public async Task<IActionResult> Index(string? q, string? trangThai)
    {
        var query = db.LICHHIEUCHUAN.AsNoTracking().Include(x => x.ThietBi).Include(x => x.NhanVien)
            .Include(x => x.NhaCungCapThueNgoai).Include(x => x.KetQua).Include(x => x.ChuKyHieuChuan).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.MaLich.Contains(q) || x.ThietBi.TenTB.Contains(q) || x.MaTB.Contains(q));
        if (!string.IsNullOrWhiteSpace(trangThai)) query = query.Where(x => x.TrangThai == trangThai);
        ViewData["Query"] = q; ViewData["TrangThai"] = trangThai;
        return View(await query.OrderByDescending(x => x.NgayDuKien).ToListAsync());
    }
    public async Task<IActionResult> Create(string? maTB)
    {
        var form = new LichForm { MaLich = MaGenerator.Next("LHC", await db.LICHHIEUCHUAN.Select(x => x.MaLich).ToListAsync()), MaTB = maTB ?? "" };
        await Lists(form); return View("Form", form);
    }
    public async Task<IActionResult> Edit(string id)
    {
        var entity = await db.LICHHIEUCHUAN.AsNoTracking().Include(x => x.ChuKyHieuChuan).Include(x => x.KetQua).FirstOrDefaultAsync(x => x.MaLich == id);
        if (entity is null) return NotFound();
        if (entity.KetQua is not null) { TempData["Error"] = "Lịch đã có kết quả, không thể sửa."; return RedirectToAction(nameof(Index)); }
        var form = new LichForm { MaLich = entity.MaLich, MaTB = entity.MaTB, LoaiCongViec = entity.LoaiCongViec,
            NgayDuKien = entity.NgayDuKien, ChuKy = entity.ChuKyHieuChuan.ChuKy, MaNV = entity.MaNV, MaNCC_ThueNgoai = entity.MaNCC_ThueNgoai };
        ViewData["Edit"] = true; await Lists(form); return View("Form", form);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Create(LichForm form) => Save(form, false);
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Edit(LichForm form) => Save(form, true);
    private async Task<IActionResult> Save(LichForm form, bool edit)
    {
        if (ModelState.IsValid)
        {
            try { await workflow.SaveLichAsync(form, edit); TempData["Success"] = "Đã lưu lịch hiệu chuẩn."; return RedirectToAction(nameof(Index)); }
            catch (BusinessRuleException ex) { ModelState.AddModelError("", ex.Message); }
            catch (DbUpdateException) { ModelState.AddModelError("", "Lịch hoặc chu kỳ bị trùng/thay đổi. Hãy kiểm tra dữ liệu và tải lại trang."); }
        }
        ViewData["Edit"] = edit; await Lists(form); return View("Form", form);
    }
    [HttpGet]
    public async Task<IActionResult> ChuKy(string maTB, string loaiCongViec)
    {
        var cycle = await db.CHUKYHIEUCHUAN.AsNoTracking().FirstOrDefaultAsync(x => x.MaTB == maTB && x.LoaiCongViec == loaiCongViec);
        return Json(new { chuKy = cycle?.ChuKy });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var entity = await db.LICHHIEUCHUAN.Include(x => x.KetQua).FirstOrDefaultAsync(x => x.MaLich == id);
        if (entity is null) return NotFound();
        if (entity.KetQua is not null) { TempData["Error"] = "Lịch đã có kết quả, không thể xóa."; return RedirectToAction(nameof(Index)); }
        db.Remove(entity);
        try { await db.SaveChangesAsync(); await audit.LogAsync("XOA", "LICHHIEUCHUAN", id); TempData["Success"] = "Đã xóa lịch."; }
        catch (DbUpdateException) { TempData["Error"] = "Lịch đã có dữ liệu liên quan, không thể xóa."; }
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Huy(string id)
    {
        var entity = await db.LICHHIEUCHUAN.Include(x => x.KetQua).FirstOrDefaultAsync(x => x.MaLich == id);
        if (entity is null) return NotFound();
        if (entity.KetQua is not null) TempData["Error"] = "Lịch đã có kết quả, không thể hủy.";
        else { entity.TrangThai = "Đã hủy"; await db.SaveChangesAsync(); await audit.LogAsync("HUY_LICH", "LICHHIEUCHUAN", id); TempData["Success"] = "Đã hủy lịch."; }
        return RedirectToAction(nameof(Index));
    }
    private async Task Lists(LichForm form)
    {
        form.ThietBis = await db.THIETBI.AsNoTracking().Where(x => x.TrangThai != "Đã thanh lý" && x.TrangThai != "Ngừng sử dụng")
            .OrderBy(x => x.MaTB).Select(x => new SelectListItem(x.MaTB + " - " + x.TenTB, x.MaTB)).ToListAsync();
        form.NhanViens = await workflow.KyThuatViens.AsNoTracking().OrderBy(x => x.MaNV).Select(x => new SelectListItem(x.HoTen, x.MaNV)).ToListAsync();
        form.NhaCungCaps = await db.NHACUNGCAP.AsNoTracking().Where(x => x.TrangThai == "Hoạt động")
            .OrderBy(x => x.TenNCC).Select(x => new SelectListItem(x.TenNCC, x.MaNCC)).ToListAsync();
    }
}
