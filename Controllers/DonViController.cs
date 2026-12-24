using IS119_CalibrationSystem.Data;
using IS119_CalibrationSystem.Models;
using IS119_CalibrationSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IS119_CalibrationSystem.Controllers;

// Xem: Admin và Kỹ thuật viên. Thêm/sửa/xóa: chỉ Admin.
[Authorize(Roles = "Admin,KyThuatVien")]
public class DonViController(ApplicationDbContext db, IAuditLogService audit) : Controller
{
    private const string Fields = "MaDV,TenDV,NguoiPhuTrach,SDT,Email,DiaChi";

    public async Task<IActionResult> Index(string? q)
    {
        var query = db.DONVI.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(x => x.MaDV.Contains(q) || x.TenDV.Contains(q) || x.NguoiPhuTrach.Contains(q));
        }
        ViewData["Query"] = q;
        return View(await query.OrderBy(x => x.MaDV).ToListAsync());
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        var model = new DONVI { MaDV = MaGenerator.Next("DV", await db.DONVI.Select(x => x.MaDV).ToListAsync()) };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([Bind(Fields)] DONVI model)
    {
        model.MaDV = model.MaDV?.Trim() ?? string.Empty;
        if (await db.DONVI.AnyAsync(x => x.MaDV == model.MaDV))
            ModelState.AddModelError(nameof(model.MaDV), "Mã đơn vị đã tồn tại.");
        if (!ModelState.IsValid) return View(model);

        db.DONVI.Add(model);
        await db.SaveChangesAsync();
        await audit.LogAsync("THEM", "DONVI", model.MaDV, $"Thêm đơn vị {model.TenDV}");
        TempData["Success"] = $"Đã thêm đơn vị {model.MaDV}.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(string? id)
    {
        if (id is null) return NotFound();
        var model = await db.DONVI.AsNoTracking().FirstOrDefaultAsync(x => x.MaDV == id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(string id, [Bind(Fields)] DONVI model)
    {
        if (id != model.MaDV) return NotFound();
        if (!ModelState.IsValid) return View(model);

        var entity = await db.DONVI.FirstOrDefaultAsync(x => x.MaDV == id);
        if (entity is null) return NotFound();
        entity.TenDV = model.TenDV;
        entity.NguoiPhuTrach = model.NguoiPhuTrach;
        entity.SDT = model.SDT;
        entity.Email = model.Email;
        entity.DiaChi = model.DiaChi;
        await db.SaveChangesAsync();
        await audit.LogAsync("SUA", "DONVI", id, $"Sửa đơn vị {entity.TenDV}");
        TempData["Success"] = $"Đã cập nhật đơn vị {id}.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(string? id)
    {
        if (id is null) return NotFound();
        var model = await db.DONVI.AsNoTracking().FirstOrDefaultAsync(x => x.MaDV == id);
        if (model is null) return NotFound();
        ViewData["Refs"] = await CountRefsAsync(id);
        return View(model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var entity = await db.DONVI.FirstOrDefaultAsync(x => x.MaDV == id);
        if (entity is null) return NotFound();
        if (await CountRefsAsync(id) > 0)
        {
            TempData["Error"] = "Không thể xóa vì đơn vị đang được thiết bị hoặc tài khoản sử dụng.";
            return RedirectToAction(nameof(Index));
        }

        db.DONVI.Remove(entity);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Không thể xóa vì dữ liệu đang được tham chiếu.";
            return RedirectToAction(nameof(Index));
        }
        await audit.LogAsync("XOA", "DONVI", id, $"Xóa đơn vị {entity.TenDV}");
        TempData["Success"] = $"Đã xóa đơn vị {id}.";
        return RedirectToAction(nameof(Index));
    }

    // Số bản ghi đang tham chiếu tới đơn vị (FK dùng NoAction nên phải tự kiểm tra trước khi xóa).
    private async Task<int> CountRefsAsync(string maDV) =>
        await db.THIETBI.CountAsync(x => x.MaDV == maDV) + await db.Users.CountAsync(x => x.MaDV == maDV);
}
