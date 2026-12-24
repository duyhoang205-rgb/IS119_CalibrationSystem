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

[Authorize(Roles = "Admin")]
public class TaiKhoanController(UserManager<ApplicationUser> users, ApplicationDbContext db,
    IAuditLogService audit) : Controller
{
    private static readonly string[] VaiTros = ["Admin", "KyThuatVien", "NguoiDung"];

    public async Task<IActionResult> Index()
    {
        var list = await db.Users.AsNoTracking()
            .Include(x => x.NhanVien).Include(x => x.DonVi)
            .OrderBy(x => x.Email).ToListAsync();

        var currentId = users.GetUserId(User);
        var items = new List<TaiKhoanItemViewModel>();
        foreach (var u in list)
        {
            var roles = await users.GetRolesAsync(u);
            items.Add(new TaiKhoanItemViewModel
            {
                Id = u.Id,
                Email = u.Email ?? u.UserName ?? string.Empty,
                VaiTro = string.Join(", ", roles),
                LienKet = u.NhanVien is not null ? $"{u.NhanVien.MaNV} - {u.NhanVien.HoTen}"
                    : u.DonVi is not null ? $"{u.DonVi.MaDV} - {u.DonVi.TenDV}" : "",
                BiKhoa = u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.UtcNow,
                LaTaiKhoanHienTai = u.Id == currentId
            });
        }
        ViewBag.VaiTros = VaiTros;
        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadListsAsync();
        return View(new TaiKhoanCreateViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TaiKhoanCreateViewModel model)
    {
        model.MaNV = string.IsNullOrWhiteSpace(model.MaNV) ? null : model.MaNV;
        model.MaDV = string.IsNullOrWhiteSpace(model.MaDV) ? null : model.MaDV;

        if (!VaiTros.Contains(model.VaiTro))
        {
            ModelState.AddModelError(nameof(model.VaiTro), "Vai trò không hợp lệ.");
        }
        else if (model.VaiTro == "NguoiDung")
        {
            // Người dùng thiết bị gắn với đơn vị, không gắn nhân viên.
            model.MaNV = null;
            if (model.MaDV is null)
                ModelState.AddModelError(nameof(model.MaDV), "Người dùng phải thuộc một đơn vị.");
        }
        else
        {
            // Admin / Kỹ thuật viên là nhân viên nội bộ.
            model.MaDV = null;
            if (model.MaNV is null)
                ModelState.AddModelError(nameof(model.MaNV), "Admin và Kỹ thuật viên phải gắn với một nhân viên.");
        }

        if (model.MaNV is not null && !await db.NHANVIEN.AnyAsync(x => x.MaNV == model.MaNV))
            ModelState.AddModelError(nameof(model.MaNV), "Nhân viên không tồn tại.");
        if (model.MaDV is not null && !await db.DONVI.AnyAsync(x => x.MaDV == model.MaDV))
            ModelState.AddModelError(nameof(model.MaDV), "Đơn vị không tồn tại.");

        if (!ModelState.IsValid)
        {
            await LoadListsAsync();
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email, Email = model.Email, EmailConfirmed = true,
            MaNV = model.MaNV, MaDV = model.MaDV
        };
        var result = await users.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            result = await users.AddToRoleAsync(user, model.VaiTro);
            if (!result.Succeeded) await users.DeleteAsync(user); // không để lại tài khoản không có vai trò
        }

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            await LoadListsAsync();
            return View(model);
        }

        await audit.LogAsync("TAO_TAIKHOAN", "TAIKHOAN", user.Id, $"Tạo tài khoản {user.Email} - vai trò {model.VaiTro}");
        TempData["Success"] = $"Đã tạo tài khoản {user.Email}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Khoa(string id)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (user.Id == users.GetUserId(User))
        {
            TempData["Error"] = "Không thể tự khóa tài khoản đang đăng nhập.";
            return RedirectToAction(nameof(Index));
        }

        await users.SetLockoutEnabledAsync(user, true);
        await users.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
        // Đổi security stamp để phiên đăng nhập đang mở của tài khoản này mất hiệu lực.
        await users.UpdateSecurityStampAsync(user);
        await audit.LogAsync("KHOA_TAIKHOAN", "TAIKHOAN", user.Id, $"Khóa tài khoản {user.Email}");
        TempData["Success"] = $"Đã khóa tài khoản {user.Email}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MoKhoa(string id)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();

        await users.SetLockoutEndDateAsync(user, null);
        await users.ResetAccessFailedCountAsync(user);
        await audit.LogAsync("MOKHOA_TAIKHOAN", "TAIKHOAN", user.Id, $"Mở khóa tài khoản {user.Email}");
        TempData["Success"] = $"Đã mở khóa tài khoản {user.Email}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiVaiTro(string id, string vaiTro)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (!VaiTros.Contains(vaiTro)) return BadRequest();
        if (user.Id == users.GetUserId(User))
        {
            TempData["Error"] = "Không thể đổi vai trò của chính mình.";
            return RedirectToAction(nameof(Index));
        }
        if (vaiTro == "NguoiDung" && user.MaDV is null)
        {
            TempData["Error"] = "Tài khoản chưa gắn đơn vị nên không thể chuyển thành Người dùng.";
            return RedirectToAction(nameof(Index));
        }
        if (vaiTro != "NguoiDung" && user.MaNV is null)
        {
            TempData["Error"] = "Tài khoản chưa gắn nhân viên nên không thể chuyển thành Admin/Kỹ thuật viên.";
            return RedirectToAction(nameof(Index));
        }

        var current = await users.GetRolesAsync(user);
        if (current.Count > 0) await users.RemoveFromRolesAsync(user, current);
        await users.AddToRoleAsync(user, vaiTro);
        await users.UpdateSecurityStampAsync(user);
        await audit.LogAsync("DOI_VAITRO", "TAIKHOAN", user.Id,
            $"Đổi vai trò {user.Email}: {string.Join(", ", current)} -> {vaiTro}");
        TempData["Success"] = $"Đã đổi vai trò của {user.Email} thành {vaiTro}.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadListsAsync()
    {
        ViewBag.VaiTros = VaiTros;
        var nhanViens = await db.NHANVIEN.AsNoTracking().OrderBy(x => x.MaNV)
            .Select(x => new { x.MaNV, Ten = x.MaNV + " - " + x.HoTen }).ToListAsync();
        var donVis = await db.DONVI.AsNoTracking().OrderBy(x => x.MaDV)
            .Select(x => new { x.MaDV, Ten = x.MaDV + " - " + x.TenDV }).ToListAsync();
        ViewBag.NhanViens = new SelectList(nhanViens, "MaNV", "Ten");
        ViewBag.DonVis = new SelectList(donVis, "MaDV", "Ten");
    }
}
