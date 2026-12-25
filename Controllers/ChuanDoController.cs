using IS119_CalibrationSystem.Data;
using IS119_CalibrationSystem.Models;
using IS119_CalibrationSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace IS119_CalibrationSystem.Controllers;

// Chuẩn đo do Admin và Kỹ thuật viên cùng quản lý (đều được thêm/sửa/xóa).
[Authorize(Roles = "Admin,KyThuatVien")]
public class ChuanDoController(ApplicationDbContext db, IAuditLogService audit) : Controller
{
    private const string Fields = "MaChuan,TenChuan,PhamViDo,NgayHetHanHL,TrangThai,MaNCC";

    public async Task<IActionResult> Index(string? q)
    {
        var query = db.CHUANDO.AsNoTracking().Include(x => x.NhaCungCap).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(x => x.MaChuan.Contains(q) || x.TenChuan.Contains(q)
                || x.NhaCungCap.TenNCC.Contains(q));
        }
        ViewData["Query"] = q;
        return View(await query.OrderBy(x => x.MaChuan).ToListAsync());
    }

    public async Task<IActionResult> Create()
    {
        var model = new CHUANDO
        {
            MaChuan = MaGenerator.Next("CD", await db.CHUANDO.Select(x => x.MaChuan).ToListAsync()),
            NgayHetHanHL = DateTime.Today.AddYears(1)
        };
        await LoadNhaCungCapAsync(null);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Fields)] CHUANDO model)
    {
        // NhaCungCap là navigation không có trên form, bỏ lỗi "required" tự sinh của kiểu non-nullable.
        ModelState.Remove(nameof(CHUANDO.NhaCungCap));
        model.MaChuan = model.MaChuan?.Trim() ?? string.Empty;
        ValidateState(model);
        if (await db.CHUANDO.AnyAsync(x => x.MaChuan == model.MaChuan))
            ModelState.AddModelError(nameof(model.MaChuan), "Mã chuẩn đo đã tồn tại.");
        if (!string.IsNullOrEmpty(model.MaNCC) && !await db.NHACUNGCAP.AnyAsync(x => x.MaNCC == model.MaNCC))
            ModelState.AddModelError(nameof(model.MaNCC), "Nhà cung cấp không tồn tại.");
        if (!ModelState.IsValid)
        {
            await LoadNhaCungCapAsync(model.MaNCC);
            return View(model);
        }

        model.NgayHetHanHL = model.NgayHetHanHL.Date;
        db.CHUANDO.Add(model);
        await db.SaveChangesAsync();
        await audit.LogAsync("THEM", "CHUANDO", model.MaChuan, $"Thêm chuẩn đo {model.TenChuan}");
        TempData["Success"] = $"Đã thêm chuẩn đo {model.MaChuan}.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(string? id)
    {
        if (id is null) return NotFound();
        var model = await db.CHUANDO.AsNoTracking().FirstOrDefaultAsync(x => x.MaChuan == id);
        if (model is null) return NotFound();
        await LoadNhaCungCapAsync(model.MaNCC);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, [Bind(Fields)] CHUANDO model)
    {
        if (id != model.MaChuan) return NotFound();
        ValidateState(model);
        ModelState.Remove(nameof(CHUANDO.NhaCungCap));
        if (!string.IsNullOrEmpty(model.MaNCC) && !await db.NHACUNGCAP.AnyAsync(x => x.MaNCC == model.MaNCC))
            ModelState.AddModelError(nameof(model.MaNCC), "Nhà cung cấp không tồn tại.");
        if (!ModelState.IsValid)
        {
            await LoadNhaCungCapAsync(model.MaNCC);
            return View(model);
        }

        var entity = await db.CHUANDO.FirstOrDefaultAsync(x => x.MaChuan == id);
        if (entity is null) return NotFound();
        entity.TenChuan = model.TenChuan;
        entity.PhamViDo = model.PhamViDo;
        entity.NgayHetHanHL = model.NgayHetHanHL.Date;
        entity.TrangThai = model.TrangThai;
        entity.MaNCC = model.MaNCC;
        await db.SaveChangesAsync();
        await audit.LogAsync("SUA", "CHUANDO", id,
            $"Sửa chuẩn đo {entity.TenChuan} (hạn {entity.NgayHetHanHL:dd/MM/yyyy}, trạng thái: {entity.TrangThai})");
        TempData["Success"] = $"Đã cập nhật chuẩn đo {id}.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(string? id)
    {
        if (id is null) return NotFound();
        var model = await db.CHUANDO.AsNoTracking().Include(x => x.NhaCungCap)
            .FirstOrDefaultAsync(x => x.MaChuan == id);
        if (model is null) return NotFound();
        ViewData["Refs"] = await CountRefsAsync(id);
        return View(model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var entity = await db.CHUANDO.FirstOrDefaultAsync(x => x.MaChuan == id);
        if (entity is null) return NotFound();
        if (await CountRefsAsync(id) > 0)
        {
            TempData["Error"] = "Không thể xóa vì chuẩn đo đã được dùng trong kết quả hoặc có cảnh báo. Hãy chuyển trạng thái sang ngừng sử dụng.";
            return RedirectToAction(nameof(Index));
        }

        db.CHUANDO.Remove(entity);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Không thể xóa vì dữ liệu đang được tham chiếu.";
            return RedirectToAction(nameof(Index));
        }
        await audit.LogAsync("XOA", "CHUANDO", id, $"Xóa chuẩn đo {entity.TenChuan}");
        TempData["Success"] = $"Đã xóa chuẩn đo {id}.";
        return RedirectToAction(nameof(Index));
    }

    private void ValidateState(CHUANDO model)
    {
        if (!new[] { "Khả dụng", "Đang bảo trì", "Ngừng sử dụng" }.Contains(model.TrangThai))
            ModelState.AddModelError(nameof(model.TrangThai), "Trạng thái chuẩn không hợp lệ.");
        if (model.NgayHetHanHL == default) ModelState.AddModelError(nameof(model.NgayHetHanHL), "Chọn ngày hết hạn hiệu lực.");
    }

    private async Task<int> CountRefsAsync(string maChuan) =>
        await db.SUDUNGCHUAN.CountAsync(x => x.MaChuan == maChuan)
        + await db.CANHBAO.CountAsync(x => x.MaChuan == maChuan);

    // Chỉ cho chọn nhà cung cấp đang hoạt động (giữ nguyên nhà cung cấp hiện tại khi sửa).
    private async Task LoadNhaCungCapAsync(string? selected)
    {
        var list = await db.NHACUNGCAP.AsNoTracking()
            .Where(x => x.TrangThai == "Hoạt động" || x.MaNCC == selected)
            .OrderBy(x => x.TenNCC)
            .Select(x => new { x.MaNCC, Ten = x.MaNCC + " - " + x.TenNCC })
            .ToListAsync();
        ViewBag.NhaCungCaps = new SelectList(list, "MaNCC", "Ten", selected);
    }
}
