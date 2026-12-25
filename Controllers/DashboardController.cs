using IS119_CalibrationSystem.Data;
using IS119_CalibrationSystem.Models;
using IS119_CalibrationSystem.Services;
using IS119_CalibrationSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IS119_CalibrationSystem.Controllers;

[Authorize]
public class DashboardController(ApplicationDbContext db, UserManager<ApplicationUser> users, CanhBaoScanner scanner) : Controller
{
    public async Task<IActionResult> Index() => View(await Summary());
    public async Task<IActionResult> Data() => Json(await Summary());
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> QuetHan()
    {
        try { var count = await scanner.ScanAsync(HttpContext.RequestAborted); TempData["Success"] = $"Đã quét hạn, tạo {count} cảnh báo mới. Email được gửi khi SMTP đã cấu hình."; }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException) { TempData["Error"] = "Lượt quét chưa hoàn tất. Xem log máy chủ và thử lại sau."; }
        return RedirectToAction(nameof(Index));
    }
    private async Task<DashboardViewModel> Summary()
    {
        var staff = User.IsInRole("Admin") || User.IsInRole("KyThuatVien");
        var unit = staff ? null : (await users.GetUserAsync(User))?.MaDV;
        var devices = db.THIETBI.AsNoTracking().Where(x => staff || x.MaDV == unit);
        var schedules = db.LICHHIEUCHUAN.AsNoTracking().Where(x => staff || x.ThietBi.MaDV == unit);
        var results = db.KETQUA.AsNoTracking().Where(x => staff || x.LichHieuChuan.ThietBi.MaDV == unit);
        var certs = db.CHUNGCHI.AsNoTracking().Where(x => staff || x.KetQua.LichHieuChuan.ThietBi.MaDV == unit);
        var alerts = db.CANHBAO.AsNoTracking().Where(x => staff || (x.ThietBi != null && x.ThietBi.MaDV == unit)
            || (x.ChungChi != null && x.ChungChi.KetQua.LichHieuChuan.ThietBi.MaDV == unit));
        return new DashboardViewModel {
            SoThietBi = await devices.CountAsync(), SoLichCho = await schedules.CountAsync(x => x.TrangThai == "Chờ thực hiện"),
            SoChungChi = await certs.CountAsync(), SoCanhBao = await alerts.CountAsync(x => x.TrangThaiXuLy != "Đã xử lý"),
            KetQuas = await results.GroupBy(x => x.KetLuan).Select(x => new { Key = x.Key, Count = x.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count),
            ThietBis = await devices.GroupBy(x => x.TrangThai).Select(x => new { Key = x.Key, Count = x.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count),
            CanhBaos = await alerts.GroupBy(x => x.TrangThaiXuLy).Select(x => new { Key = x.Key, Count = x.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count)
        };
    }
}
