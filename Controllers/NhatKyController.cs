using IS119_CalibrationSystem.Data;
using IS119_CalibrationSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IS119_CalibrationSystem.Controllers;

[Authorize(Roles = "Admin")]
public class NhatKyController(ApplicationDbContext db) : Controller
{
    private const int SoDongToiDa = 200;

    public async Task<IActionResult> Index(string? hanhDong, string? tenBang, DateTime? tuNgay, DateTime? denNgay)
    {
        IQueryable<NHATKYHEHTHONG> query = db.NHATKYHEHTHONG.AsNoTracking().Include(x => x.TaiKhoan);

        if (!string.IsNullOrWhiteSpace(hanhDong)) query = query.Where(x => x.HanhDong == hanhDong);
        if (!string.IsNullOrWhiteSpace(tenBang)) query = query.Where(x => x.TenBang == tenBang);
        // Người dùng chọn ngày theo giờ máy, nhật ký lưu UTC nên đổi sang UTC trước khi so sánh.
        if (tuNgay.HasValue)
        {
            var from = tuNgay.Value.Date.ToUniversalTime();
            query = query.Where(x => x.ThoiGian >= from);
        }
        if (denNgay.HasValue)
        {
            var to = denNgay.Value.Date.AddDays(1).ToUniversalTime();
            query = query.Where(x => x.ThoiGian < to);
        }

        var total = await query.CountAsync();
        var rows = await query.OrderByDescending(x => x.ThoiGian).ThenByDescending(x => x.MaNK)
            .Take(SoDongToiDa).ToListAsync();

        ViewBag.HanhDongs = await db.NHATKYHEHTHONG.Select(x => x.HanhDong).Distinct().OrderBy(x => x).ToListAsync();
        ViewBag.TenBangs = await db.NHATKYHEHTHONG.Where(x => x.TenBang != null)
            .Select(x => x.TenBang!).Distinct().OrderBy(x => x).ToListAsync();
        ViewBag.Total = total;
        ViewBag.SoDongToiDa = SoDongToiDa;
        ViewData["HanhDong"] = hanhDong;
        ViewData["TenBang"] = tenBang;
        ViewData["TuNgay"] = tuNgay?.ToString("yyyy-MM-dd");
        ViewData["DenNgay"] = denNgay?.ToString("yyyy-MM-dd");
        return View(rows);
    }
}
