using IS119_CalibrationSystem.Data;
using IS119_CalibrationSystem.Services;
using IS119_CalibrationSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace IS119_CalibrationSystem.Controllers;

[Authorize(Roles = "Admin,KyThuatVien")]
public class KetQuaController(ApplicationDbContext db, CalibrationWorkflow workflow, IAuditLogService audit) : Controller
{
    public async Task<IActionResult> Index() => View(await db.KETQUA.AsNoTracking().Include(x => x.LichHieuChuan).ThenInclude(x => x.ThietBi)
        .Include(x => x.ChungChi).OrderByDescending(x => x.NgayThucHien).ToListAsync());
    public async Task<IActionResult> Details(string id)
    {
        var entity = await db.KETQUA.AsNoTracking().Include(x => x.LichHieuChuan).ThenInclude(x => x.ThietBi)
            .Include(x => x.ChungChi).Include(x => x.SuDungChuans).ThenInclude(x => x.ChuanDo).FirstOrDefaultAsync(x => x.MaKQ == id);
        return entity is null ? NotFound() : View(entity);
    }
    public async Task<IActionResult> Create(string? maLich)
    {
        var form = new KetQuaForm { MaKQ = MaGenerator.Next("KQ", await db.KETQUA.Select(x => x.MaKQ).ToListAsync()), MaLich = maLich ?? "" };
        await Lists(form); return View("Form", form);
    }
    public async Task<IActionResult> Edit(string id)
    {
        var entity = await db.KETQUA.AsNoTracking().Include(x => x.ChungChi).Include(x => x.SuDungChuans).FirstOrDefaultAsync(x => x.MaKQ == id);
        if (entity is null) return NotFound();
        if (entity.ChungChi is not null) { TempData["Error"] = "Đã cấp chứng chỉ, không thể sửa kết quả."; return RedirectToAction(nameof(Details), new { id }); }
        var form = new KetQuaForm { MaKQ = entity.MaKQ, MaLich = entity.MaLich, NgayThucHien = entity.NgayThucHien,
            GiaTriDo = entity.GiaTriDo, SaiSo = entity.SaiSo, GioiHanSaiSo = entity.GioiHanSaiSo,
            MaChuans = entity.SuDungChuans.Select(x => x.MaChuan).ToArray(), GhiChu = entity.SuDungChuans.FirstOrDefault()?.GhiChu };
        ViewData["Edit"] = true; await Lists(form); return View("Form", form);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Create(KetQuaForm form) => Save(form, false);
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Edit(KetQuaForm form) => Save(form, true);
    private async Task<IActionResult> Save(KetQuaForm form, bool edit)
    {
        if (ModelState.IsValid)
        {
            try { await workflow.SaveKetQuaAsync(form, edit); TempData["Success"] = "Đã ghi nhận kết quả và tự đánh giá theo ngưỡng sai số."; return RedirectToAction(nameof(Details), new { id = form.MaKQ }); }
            catch (BusinessRuleException ex) { ModelState.AddModelError("", ex.Message); }
            catch (DbUpdateException) { ModelState.AddModelError("", "Kết quả bị trùng hoặc dữ liệu liên quan đã thay đổi. Hãy tải lại trang."); }
        }
        ViewData["Edit"] = edit; await Lists(form); return View("Form", form);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var entity = await db.KETQUA.Include(x => x.ChungChi).Include(x => x.SuDungChuans).Include(x => x.LichHieuChuan).FirstOrDefaultAsync(x => x.MaKQ == id);
        if (entity is null) return NotFound();
        if (entity.ChungChi is not null) { TempData["Error"] = "Kết quả đã cấp chứng chỉ, không thể xóa."; return RedirectToAction(nameof(Details), new { id }); }
        await using var transaction = await db.Database.BeginTransactionAsync();
        db.RemoveRange(entity.SuDungChuans); db.Remove(entity); entity.LichHieuChuan.TrangThai = "Chờ thực hiện";
        try { await db.SaveChangesAsync(); await audit.LogAsync("XOA", "KETQUA", id); await transaction.CommitAsync(); TempData["Success"] = "Đã xóa kết quả."; }
        catch (DbUpdateException) { await transaction.RollbackAsync(); TempData["Error"] = "Kết quả đang được tham chiếu, không thể xóa."; }
        return RedirectToAction(nameof(Index));
    }
    private async Task Lists(KetQuaForm form)
    {
        var edit = ViewData["Edit"] as bool? == true;
        form.Lichs = await db.LICHHIEUCHUAN.AsNoTracking().Where(x => (x.KetQua == null && x.TrangThai != "Đã hủy") || (edit && x.MaLich == form.MaLich))
            .OrderBy(x => x.MaLich).Select(x => new SelectListItem(x.MaLich + " - " + x.MaTB + " - " + x.LoaiCongViec, x.MaLich)).ToListAsync();
        form.Chuans = await db.CHUANDO.AsNoTracking().Where(x => x.TrangThai == "Khả dụng" && x.NgayHetHanHL >= DateTime.Today)
            .OrderBy(x => x.MaChuan).Select(x => new SelectListItem(x.MaChuan + " - " + x.TenChuan + " (hạn " + x.NgayHetHanHL.ToString("dd/MM/yyyy") + ")", x.MaChuan)).ToListAsync();
    }
}
