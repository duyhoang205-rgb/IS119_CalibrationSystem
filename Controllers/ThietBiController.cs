using ClosedXML.Excel;
using IS119_CalibrationSystem.Data;
using IS119_CalibrationSystem.Models;
using IS119_CalibrationSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QRCoder;

namespace IS119_CalibrationSystem.Controllers;

// Mọi người dùng đã đăng nhập được xem (Người dùng chỉ thấy thiết bị của đơn vị mình).
// Thêm/sửa/xóa/thanh lý/xuất Excel: Admin và Kỹ thuật viên.
[Authorize]
public class ThietBiController(ApplicationDbContext db, IAuditLogService audit,
    UserManager<ApplicationUser> users) : Controller
{
    public static readonly string[] TrangThais = ["Đang sử dụng", "Đang bảo trì", "Ngừng sử dụng", "Đã thanh lý"];
    private const string DaThanhLy = "Đã thanh lý";
    private const string Fields = "MaTB,TenTB,Model,SoSerial,TrangThai,MaDV,MaNCC";

    // Người dùng thường (không phải Admin/KTV) chỉ được xem thiết bị thuộc đơn vị của mình.
    private bool ViewerOnly => !(User.IsInRole("Admin") || User.IsInRole("KyThuatVien"));

    // ---------- Danh sách ----------
    public async Task<IActionResult> Index(string? q, string? trangThai, string? maDV)
    {
        var query = await FilterAsync(q, trangThai, maDV);
        var donVis = await db.DONVI.AsNoTracking().OrderBy(x => x.MaDV)
            .Select(x => new { x.MaDV, Ten = x.MaDV + " - " + x.TenDV }).ToListAsync();

        ViewData["Query"] = q;
        ViewData["TrangThai"] = trangThai;
        ViewData["MaDV"] = maDV;
        ViewBag.TrangThais = TrangThais;
        ViewBag.DonVis = new SelectList(donVis, "MaDV", "Ten", maDV);
        return View(await query.OrderBy(x => x.MaTB).ToListAsync());
    }

    public async Task<IActionResult> Details(string? id)
    {
        if (id is null) return NotFound();
        var model = await db.THIETBI.AsNoTracking().Include(x => x.DonVi).Include(x => x.NhaCungCap)
            .FirstOrDefaultAsync(x => x.MaTB == id);
        if (model is null) return NotFound();
        if (!await CanViewAsync(model)) return Forbid();

        ViewData["SoLich"] = await db.LICHHIEUCHUAN.CountAsync(x => x.MaTB == id);
        ViewData["SoCanhBao"] = await db.CANHBAO.CountAsync(x => x.MaTB == id);
        return View(model);
    }

    // ---------- Thêm ----------
    [Authorize(Roles = "Admin,KyThuatVien")]
    public async Task<IActionResult> Create()
    {
        var model = new THIETBI { MaTB = MaGenerator.Next("TB", await db.THIETBI.Select(x => x.MaTB).ToListAsync()) };
        await LoadListsAsync(null, null);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,KyThuatVien")]
    public async Task<IActionResult> Create([Bind(Fields)] THIETBI model)
    {
        // MaQR do hệ thống sinh; DonVi/NhaCungCap là navigation không có trên form.
        ModelState.Remove(nameof(THIETBI.MaQR));
        ModelState.Remove(nameof(THIETBI.DonVi));
        ModelState.Remove(nameof(THIETBI.NhaCungCap));

        model.MaTB = model.MaTB?.Trim() ?? string.Empty;
        model.MaQR = $"IS119-{model.MaTB}";

        if (await db.THIETBI.AnyAsync(x => x.MaTB == model.MaTB))
            ModelState.AddModelError(nameof(model.MaTB), "Mã thiết bị đã tồn tại.");
        else if (await db.THIETBI.AnyAsync(x => x.MaQR == model.MaQR))
            ModelState.AddModelError(nameof(model.MaTB), "Mã QR sinh ra bị trùng, hãy đổi mã thiết bị.");
        await ValidateAsync(model, null);

        if (!ModelState.IsValid)
        {
            await LoadListsAsync(model.MaDV, model.MaNCC);
            return View(model);
        }

        db.THIETBI.Add(model);
        await db.SaveChangesAsync();
        await audit.LogAsync("THEM", "THIETBI", model.MaTB, $"Thêm thiết bị {model.TenTB} (QR: {model.MaQR})");
        TempData["Success"] = $"Đã thêm thiết bị {model.MaTB} và sinh mã QR.";
        return RedirectToAction(nameof(Details), new { id = model.MaTB });
    }

    // ---------- Sửa ----------
    [Authorize(Roles = "Admin,KyThuatVien")]
    public async Task<IActionResult> Edit(string? id)
    {
        if (id is null) return NotFound();
        var model = await db.THIETBI.AsNoTracking().FirstOrDefaultAsync(x => x.MaTB == id);
        if (model is null) return NotFound();
        await LoadListsAsync(model.MaDV, model.MaNCC);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,KyThuatVien")]
    public async Task<IActionResult> Edit(string id, [Bind(Fields)] THIETBI model)
    {
        if (id != model.MaTB) return NotFound();
        ModelState.Remove(nameof(THIETBI.MaQR));
        ModelState.Remove(nameof(THIETBI.DonVi));
        ModelState.Remove(nameof(THIETBI.NhaCungCap));

        var entity = await db.THIETBI.FirstOrDefaultAsync(x => x.MaTB == id);
        if (entity is null) return NotFound();
        model.MaQR = entity.MaQR;
        await ValidateAsync(model, id);

        if (!ModelState.IsValid)
        {
            await LoadListsAsync(model.MaDV, model.MaNCC);
            return View(model);
        }

        var trangThaiCu = entity.TrangThai;
        entity.TenTB = model.TenTB;
        entity.Model = model.Model;
        entity.SoSerial = model.SoSerial;
        entity.TrangThai = model.TrangThai;
        entity.MaDV = model.MaDV;
        entity.MaNCC = model.MaNCC;
        await db.SaveChangesAsync();

        var noiDung = trangThaiCu == entity.TrangThai
            ? $"Sửa thiết bị {entity.TenTB}"
            : $"Sửa thiết bị {entity.TenTB}, đổi trạng thái: {trangThaiCu} -> {entity.TrangThai}";
        await audit.LogAsync("SUA", "THIETBI", id, noiDung);
        TempData["Success"] = $"Đã cập nhật thiết bị {id}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Thanh lý ----------
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,KyThuatVien")]
    public async Task<IActionResult> ThanhLy(string id)
    {
        var entity = await db.THIETBI.FirstOrDefaultAsync(x => x.MaTB == id);
        if (entity is null) return NotFound();
        if (entity.TrangThai == DaThanhLy)
        {
            TempData["Error"] = "Thiết bị này đã được thanh lý trước đó.";
            return RedirectToAction(nameof(Details), new { id });
        }

        entity.TrangThai = DaThanhLy;
        await db.SaveChangesAsync();
        await audit.LogAsync("THANHLY", "THIETBI", id, $"Thanh lý thiết bị {entity.TenTB}");
        TempData["Success"] = $"Đã chuyển thiết bị {id} sang trạng thái thanh lý.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- Xóa ----------
    [Authorize(Roles = "Admin,KyThuatVien")]
    public async Task<IActionResult> Delete(string? id)
    {
        if (id is null) return NotFound();
        var model = await db.THIETBI.AsNoTracking().Include(x => x.DonVi).Include(x => x.NhaCungCap)
            .FirstOrDefaultAsync(x => x.MaTB == id);
        if (model is null) return NotFound();
        ViewData["Refs"] = await CountRefsAsync(id);
        return View(model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = "Admin,KyThuatVien")]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var entity = await db.THIETBI.FirstOrDefaultAsync(x => x.MaTB == id);
        if (entity is null) return NotFound();
        if (await CountRefsAsync(id) > 0)
        {
            TempData["Error"] = "Không thể xóa vì thiết bị đã có chu kỳ, lịch hiệu chuẩn hoặc cảnh báo. Hãy chuyển sang trạng thái thanh lý.";
            return RedirectToAction(nameof(Details), new { id });
        }

        db.THIETBI.Remove(entity);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Không thể xóa vì dữ liệu đang được tham chiếu.";
            return RedirectToAction(nameof(Details), new { id });
        }
        await audit.LogAsync("XOA", "THIETBI", id, $"Xóa thiết bị {entity.TenTB}");
        TempData["Success"] = $"Đã xóa thiết bị {id}.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- QR ----------
    // Ảnh PNG của mã QR. Nội dung QR là đường dẫn tra cứu nên quét bằng camera điện thoại cũng mở được trang.
    public async Task<IActionResult> QrImage(string? id, bool download = false)
    {
        if (id is null) return NotFound();
        var tb = await db.THIETBI.AsNoTracking().FirstOrDefaultAsync(x => x.MaTB == id);
        if (tb is null) return NotFound();
        if (!await CanViewAsync(tb)) return Forbid();

        var png = BuildQrPng(tb.MaQR);
        return download ? File(png, "image/png", $"QR_{tb.MaTB}.png") : File(png, "image/png");
    }

    // Trang in nhãn QR cho một hoặc nhiều thiết bị.
    public async Task<IActionResult> InNhan(string[]? ids)
    {
        if (ids is null || ids.Length == 0)
        {
            TempData["Error"] = "Hãy chọn ít nhất một thiết bị để in nhãn.";
            return RedirectToAction(nameof(Index));
        }

        var query = await FilterAsync(null, null, null);
        var list = await query.Where(x => ids.Contains(x.MaTB)).OrderBy(x => x.MaTB).ToListAsync();
        if (list.Count == 0) return NotFound();
        return View(list);
    }

    // Trang quét camera (html5-qrcode) hoặc nhập tay mã QR.
    public IActionResult Quet() => View();

    // Nhận mã (có thể là mã QR, mã thiết bị hoặc cả đường dẫn đọc được từ QR) rồi chuyển tới trang chi tiết.
    public async Task<IActionResult> TraCuu(string? ma)
    {
        if (string.IsNullOrWhiteSpace(ma)) return RedirectToAction(nameof(Quet));

        var code = NormalizeCode(ma);
        var tb = await db.THIETBI.AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaQR == code || x.MaTB == code);
        if (tb is null)
        {
            TempData["Error"] = $"Không tìm thấy thiết bị ứng với mã “{code}”.";
            return RedirectToAction(nameof(Quet));
        }
        if (!await CanViewAsync(tb)) return Forbid();
        return RedirectToAction(nameof(Details), new { id = tb.MaTB });
    }

    // ---------- Excel ----------
    [Authorize(Roles = "Admin,KyThuatVien")]
    public async Task<IActionResult> XuatExcel(string? q, string? trangThai, string? maDV)
    {
        var query = await FilterAsync(q, trangThai, maDV);
        var list = await query.OrderBy(x => x.MaTB).ToListAsync();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("ThietBi");
        string[] headers = ["STT", "Mã thiết bị", "Tên thiết bị", "Model", "Số serial", "Mã QR",
            "Trạng thái", "Đơn vị", "Nhà cung cấp"];
        for (var i = 0; i < headers.Length; i++) ws.Cell(1, i + 1).Value = headers[i];

        var head = ws.Range(1, 1, 1, headers.Length);
        head.Style.Font.Bold = true;
        head.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E2F3");

        for (var r = 0; r < list.Count; r++)
        {
            var t = list[r];
            var row = r + 2;
            ws.Cell(row, 1).Value = r + 1;
            ws.Cell(row, 2).Value = t.MaTB;
            ws.Cell(row, 3).Value = t.TenTB;
            ws.Cell(row, 4).Value = t.Model;
            ws.Cell(row, 5).Value = t.SoSerial;
            ws.Cell(row, 6).Value = t.MaQR;
            ws.Cell(row, 7).Value = t.TrangThai;
            ws.Cell(row, 8).Value = t.DonVi.TenDV;
            ws.Cell(row, 9).Value = t.NhaCungCap.TenNCC;
        }
        ws.SheetView.FreezeRows(1);
        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        await audit.LogAsync("XUAT_EXCEL", "THIETBI", null, $"Xuất {list.Count} thiết bị ra Excel");
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"DanhSachThietBi_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }

    // ---------- Hàm dùng chung ----------
    private async Task<IQueryable<THIETBI>> FilterAsync(string? q, string? trangThai, string? maDV)
    {
        var query = db.THIETBI.AsNoTracking().Include(x => x.DonVi).Include(x => x.NhaCungCap).AsQueryable();

        if (ViewerOnly)
        {
            var unit = (await users.GetUserAsync(User))?.MaDV;
            query = query.Where(x => x.MaDV == unit);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(x => x.MaTB.Contains(q) || x.TenTB.Contains(q) || x.Model.Contains(q)
                || x.SoSerial.Contains(q) || x.MaQR.Contains(q));
        }
        if (!string.IsNullOrWhiteSpace(trangThai)) query = query.Where(x => x.TrangThai == trangThai);
        if (!string.IsNullOrWhiteSpace(maDV)) query = query.Where(x => x.MaDV == maDV);
        return query;
    }

    private async Task<bool> CanViewAsync(THIETBI tb)
    {
        if (!ViewerOnly) return true;
        var unit = (await users.GetUserAsync(User))?.MaDV;
        return unit is not null && unit == tb.MaDV;
    }

    private async Task ValidateAsync(THIETBI model, string? currentMaTB)
    {
        if (!TrangThais.Contains(model.TrangThai))
            ModelState.AddModelError(nameof(model.TrangThai), "Trạng thái không hợp lệ.");
        if (!string.IsNullOrEmpty(model.MaDV) && !await db.DONVI.AnyAsync(x => x.MaDV == model.MaDV))
            ModelState.AddModelError(nameof(model.MaDV), "Đơn vị không tồn tại.");
        if (!string.IsNullOrEmpty(model.MaNCC) && !await db.NHACUNGCAP.AnyAsync(x => x.MaNCC == model.MaNCC))
            ModelState.AddModelError(nameof(model.MaNCC), "Nhà cung cấp không tồn tại.");
        if (!string.IsNullOrWhiteSpace(model.Model) && !string.IsNullOrWhiteSpace(model.SoSerial)
            && await db.THIETBI.AnyAsync(x => x.Model == model.Model && x.SoSerial == model.SoSerial
                && x.MaTB != currentMaTB))
            ModelState.AddModelError(nameof(model.SoSerial), "Đã có thiết bị cùng Model và Số serial này.");
    }

    private async Task<int> CountRefsAsync(string maTB) =>
        await db.CHUKYHIEUCHUAN.CountAsync(x => x.MaTB == maTB)
        + await db.LICHHIEUCHUAN.CountAsync(x => x.MaTB == maTB)
        + await db.CANHBAO.CountAsync(x => x.MaTB == maTB);

    // Đơn vị: chọn tất cả. Nhà cung cấp: chỉ đang hoạt động (giữ nguyên nhà cung cấp hiện tại khi sửa).
    private async Task LoadListsAsync(string? maDV, string? maNCC)
    {
        var donVis = await db.DONVI.AsNoTracking().OrderBy(x => x.MaDV)
            .Select(x => new { x.MaDV, Ten = x.MaDV + " - " + x.TenDV }).ToListAsync();
        var nccs = await db.NHACUNGCAP.AsNoTracking()
            .Where(x => x.TrangThai == "Hoạt động" || x.MaNCC == maNCC)
            .OrderBy(x => x.TenNCC)
            .Select(x => new { x.MaNCC, Ten = x.MaNCC + " - " + x.TenNCC }).ToListAsync();
        ViewBag.DonVis = new SelectList(donVis, "MaDV", "Ten", maDV);
        ViewBag.NhaCungCaps = new SelectList(nccs, "MaNCC", "Ten", maNCC);
        ViewBag.TrangThais = TrangThais;
    }

    private byte[] BuildQrPng(string maQR)
    {
        var url = Url.Action(nameof(TraCuu), "ThietBi", new { ma = maQR }, Request.Scheme) ?? maQR;
        var generator = new QRCodeGenerator();
        var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data);
        return png.GetGraphic(12);
    }

    // QR chứa đường dẫn ".../ThietBi/TraCuu?ma=IS119-TB001"; nhập tay thì chỉ có mã. Lấy phần mã ra.
    private static string NormalizeCode(string raw)
    {
        raw = raw.Trim();
        if (Uri.TryCreate(raw, UriKind.Absolute, out var uri))
        {
            var fromQuery = System.Web.HttpUtility.ParseQueryString(uri.Query)["ma"];
            if (!string.IsNullOrWhiteSpace(fromQuery)) return fromQuery.Trim();
            raw = uri.Segments.Last().Trim('/');
        }
        return Uri.UnescapeDataString(raw);
    }
}
