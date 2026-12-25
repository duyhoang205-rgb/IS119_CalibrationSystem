using IS119_CalibrationSystem.Data;
using IS119_CalibrationSystem.Models;
using IS119_CalibrationSystem.Services;
using IS119_CalibrationSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace IS119_CalibrationSystem.Controllers;

[Authorize(Roles = "Admin,KyThuatVien")]
public class ChuKyController(ApplicationDbContext db, IAuditLogService audit) : Controller
{
    public async Task<IActionResult> Index() => View(await db.CHUKYHIEUCHUAN.AsNoTracking()
        .Include(x => x.ThietBi).OrderBy(x => x.MaTB).ThenBy(x => x.LoaiCongViec).ToListAsync());

    public async Task<IActionResult> Create(string? maTB) { var form = new ChuKyForm { MaTB = maTB ?? "" }; await Lists(form); return View("Form", form); }
    public async Task<IActionResult> Edit(string maTB, string loaiCongViec)
    {
        var entity = await db.CHUKYHIEUCHUAN.FindAsync(maTB, loaiCongViec);
        if (entity is null) return NotFound();
        var form = new ChuKyForm { MaTB = maTB, LoaiCongViec = loaiCongViec, ChuKy = entity.ChuKy };
        ViewData["Edit"] = true; await Lists(form); return View("Form", form);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Create(ChuKyForm form) => Save(form, false);
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Edit(ChuKyForm form) => Save(form, true);

    private async Task<IActionResult> Save(ChuKyForm form, bool edit)
    {
        if (!CalibrationWorkflow.CongViecs.Contains(form.LoaiCongViec)) ModelState.AddModelError("LoaiCongViec", "Loại công việc không hợp lệ.");
        if (!await db.THIETBI.AnyAsync(x => x.MaTB == form.MaTB)) ModelState.AddModelError("MaTB", "Thiết bị không tồn tại.");
        var entity = await db.CHUKYHIEUCHUAN.FindAsync(form.MaTB, form.LoaiCongViec);
        if (!edit && entity is not null) ModelState.AddModelError("", "Cặp thiết bị / loại công việc đã có chu kỳ.");
        if (edit && entity is null) return NotFound();
        if (ModelState.IsValid)
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            if (entity is null) { entity = new CHUKYHIEUCHUAN { MaTB = form.MaTB, LoaiCongViec = form.LoaiCongViec }; db.Add(entity); }
            entity.ChuKy = form.ChuKy;
            try
            {
                await db.SaveChangesAsync();
                await audit.LogAsync(edit ? "SUA" : "THEM", "CHUKYHIEUCHUAN", $"{form.MaTB}/{form.LoaiCongViec}", $"Chu kỳ {form.ChuKy} tháng");
                await transaction.CommitAsync();
                TempData["Success"] = "Đã lưu chu kỳ hiệu chuẩn."; return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException) { await transaction.RollbackAsync(); ModelState.AddModelError("", "Không lưu được chu kỳ. Dữ liệu có thể đã thay đổi, hãy tải lại trang."); }
        }
        ViewData["Edit"] = edit; await Lists(form); return View("Form", form);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string maTB, string loaiCongViec)
    {
        var entity = await db.CHUKYHIEUCHUAN.FindAsync(maTB, loaiCongViec);
        if (entity is null) return NotFound();
        if (await db.LICHHIEUCHUAN.AnyAsync(x => x.MaTB == maTB && x.LoaiCongViec == loaiCongViec))
            TempData["Error"] = "Chu kỳ đang được lịch tham chiếu, không thể xóa.";
        else
        {
            db.Remove(entity);
            try { await db.SaveChangesAsync(); await audit.LogAsync("XOA", "CHUKYHIEUCHUAN", $"{maTB}/{loaiCongViec}"); TempData["Success"] = "Đã xóa chu kỳ."; }
            catch (DbUpdateException) { TempData["Error"] = "Chu kỳ đang được sử dụng."; }
        }
        return RedirectToAction(nameof(Index));
    }
    private async Task Lists(ChuKyForm form) => form.ThietBis = await db.THIETBI.AsNoTracking().OrderBy(x => x.MaTB)
        .Select(x => new SelectListItem(x.MaTB + " - " + x.TenTB, x.MaTB)).ToListAsync();
}
