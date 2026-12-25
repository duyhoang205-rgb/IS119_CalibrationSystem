using IS119_CalibrationSystem.Data;
using IS119_CalibrationSystem.Models;
using IS119_CalibrationSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IS119_CalibrationSystem.Controllers;

// Xem: Admin và Kỹ thuật viên. Thêm/sửa/xóa: chỉ Admin.
[Authorize(Roles = "Admin,KyThuatVien")]
public class NhaCungCapController(ApplicationDbContext db, IAuditLogService audit) : Controller
{
    private const string Fields = "MaNCC,TenNCC,SDT,Email,DiaChi,TrangThai";

    public async Task<IActionResult> Index(string? q)
    {
        var query = db.NHACUNGCAP.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(x => x.MaNCC.Contains(q) || x.TenNCC.Contains(q));
        }
        ViewData["Query"] = q;
        return View(await query.OrderBy(x => x.MaNCC).ToListAsync());
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        var model = new NHACUNGCAP { MaNCC = MaGenerator.Next("NCC", await db.NHACUNGCAP.Select(x => x.MaNCC).ToListAsync()) };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([Bind(Fields)] NHACUNGCAP model)
    {
        model.MaNCC = model.MaNCC?.Trim() ?? string.Empty;
        ValidateState(model);
        if (await db.NHACUNGCAP.AnyAsync(x => x.MaNCC == model.MaNCC))
            ModelState.AddModelError(nameof(model.MaNCC), "Mã nhà cung cấp đã tồn tại.");
        if (!ModelState.IsValid) return View(model);

        db.NHACUNGCAP.Add(model);
        await db.SaveChangesAsync();
        await audit.LogAsync("THEM", "NHACUNGCAP", model.MaNCC, $"Thêm nhà cung cấp {model.TenNCC}");
        TempData["Success"] = $"Đã thêm nhà cung cấp {model.MaNCC}.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(string? id)
    {
        if (id is null) return NotFound();
        var model = await db.NHACUNGCAP.AsNoTracking().FirstOrDefaultAsync(x => x.MaNCC == id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(string id, [Bind(Fields)] NHACUNGCAP model)
    {
        if (id != model.MaNCC) return NotFound();
        ValidateState(model);
        if (!ModelState.IsValid) return View(model);

        var entity = await db.NHACUNGCAP.FirstOrDefaultAsync(x => x.MaNCC == id);
        if (entity is null) return NotFound();
        entity.TenNCC = model.TenNCC;
        entity.SDT = model.SDT;
        entity.Email = model.Email;
        entity.DiaChi = model.DiaChi;
        entity.TrangThai = model.TrangThai;
        await db.SaveChangesAsync();
        await audit.LogAsync("SUA", "NHACUNGCAP", id, $"Sửa nhà cung cấp {entity.TenNCC} (trạng thái: {entity.TrangThai})");
        TempData["Success"] = $"Đã cập nhật nhà cung cấp {id}.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(string? id)
    {
        if (id is null) return NotFound();
        var model = await db.NHACUNGCAP.AsNoTracking().FirstOrDefaultAsync(x => x.MaNCC == id);
        if (model is null) return NotFound();
        ViewData["Refs"] = await CountRefsAsync(id);
        return View(model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var entity = await db.NHACUNGCAP.FirstOrDefaultAsync(x => x.MaNCC == id);
        if (entity is null) return NotFound();
        if (await CountRefsAsync(id) > 0)
        {
            TempData["Error"] = "Không thể xóa vì nhà cung cấp đang có thiết bị, chuẩn đo hoặc lịch liên quan. Hãy chuyển trạng thái sang ngừng hoạt động.";
            return RedirectToAction(nameof(Index));
        }

        db.NHACUNGCAP.Remove(entity);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Không thể xóa vì dữ liệu đang được tham chiếu.";
            return RedirectToAction(nameof(Index));
        }
        await audit.LogAsync("XOA", "NHACUNGCAP", id, $"Xóa nhà cung cấp {entity.TenNCC}");
        TempData["Success"] = $"Đã xóa nhà cung cấp {id}.";
        return RedirectToAction(nameof(Index));
    }

    private void ValidateState(NHACUNGCAP model)
    {
        if (!new[] { "Hoạt động", "Ngừng hoạt động" }.Contains(model.TrangThai))
            ModelState.AddModelError(nameof(model.TrangThai), "Trạng thái nhà cung cấp không hợp lệ.");
    }

    private async Task<int> CountRefsAsync(string maNCC) =>
        await db.THIETBI.CountAsync(x => x.MaNCC == maNCC)
        + await db.CHUANDO.CountAsync(x => x.MaNCC == maNCC)
        + await db.LICHHIEUCHUAN.CountAsync(x => x.MaNCC_ThueNgoai == maNCC);
}
