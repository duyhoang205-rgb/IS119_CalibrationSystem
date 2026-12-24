using IS119_CalibrationSystem.Data;
using IS119_CalibrationSystem.Models;
using IS119_CalibrationSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IS119_CalibrationSystem.Controllers;

// Xem: Admin và Kỹ thuật viên. Thêm/sửa/xóa: chỉ Admin.
[Authorize(Roles = "Admin,KyThuatVien")]
public class NhanVienController(ApplicationDbContext db, IAuditLogService audit) : Controller
{
    private const string Fields = "MaNV,HoTen,ChucVu,Email";

    public async Task<IActionResult> Index(string? q)
    {
        var query = db.NHANVIEN.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(x => x.MaNV.Contains(q) || x.HoTen.Contains(q) || x.Email.Contains(q));
        }
        ViewData["Query"] = q;
        return View(await query.OrderBy(x => x.MaNV).ToListAsync());
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        var model = new NHANVIEN { MaNV = MaGenerator.Next("NV", await db.NHANVIEN.Select(x => x.MaNV).ToListAsync()) };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([Bind(Fields)] NHANVIEN model)
    {
        model.MaNV = model.MaNV?.Trim() ?? string.Empty;
        if (await db.NHANVIEN.AnyAsync(x => x.MaNV == model.MaNV))
            ModelState.AddModelError(nameof(model.MaNV), "Mã nhân viên đã tồn tại.");
        if (!ModelState.IsValid) return View(model);

        db.NHANVIEN.Add(model);
        await db.SaveChangesAsync();
        await audit.LogAsync("THEM", "NHANVIEN", model.MaNV, $"Thêm nhân viên {model.HoTen}");
        TempData["Success"] = $"Đã thêm nhân viên {model.MaNV}.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(string? id)
    {
        if (id is null) return NotFound();
        var model = await db.NHANVIEN.AsNoTracking().FirstOrDefaultAsync(x => x.MaNV == id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(string id, [Bind(Fields)] NHANVIEN model)
    {
        if (id != model.MaNV) return NotFound();
        if (!ModelState.IsValid) return View(model);

        var entity = await db.NHANVIEN.FirstOrDefaultAsync(x => x.MaNV == id);
        if (entity is null) return NotFound();
        entity.HoTen = model.HoTen;
        entity.ChucVu = model.ChucVu;
        entity.Email = model.Email;
        await db.SaveChangesAsync();
        await audit.LogAsync("SUA", "NHANVIEN", id, $"Sửa nhân viên {entity.HoTen}");
        TempData["Success"] = $"Đã cập nhật nhân viên {id}.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(string? id)
    {
        if (id is null) return NotFound();
        var model = await db.NHANVIEN.AsNoTracking().FirstOrDefaultAsync(x => x.MaNV == id);
        if (model is null) return NotFound();
        ViewData["Refs"] = await CountRefsAsync(id);
        return View(model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var entity = await db.NHANVIEN.FirstOrDefaultAsync(x => x.MaNV == id);
        if (entity is null) return NotFound();
        if (await CountRefsAsync(id) > 0)
        {
            TempData["Error"] = "Không thể xóa vì nhân viên đang có lịch, cảnh báo hoặc tài khoản liên quan.";
            return RedirectToAction(nameof(Index));
        }

        db.NHANVIEN.Remove(entity);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Không thể xóa vì dữ liệu đang được tham chiếu.";
            return RedirectToAction(nameof(Index));
        }
        await audit.LogAsync("XOA", "NHANVIEN", id, $"Xóa nhân viên {entity.HoTen}");
        TempData["Success"] = $"Đã xóa nhân viên {id}.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<int> CountRefsAsync(string maNV) =>
        await db.LICHHIEUCHUAN.CountAsync(x => x.MaNV == maNV)
        + await db.CANHBAO.CountAsync(x => x.MaNV == maNV)
        + await db.Users.CountAsync(x => x.MaNV == maNV);
}
