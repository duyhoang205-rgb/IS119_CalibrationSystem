using System.Security.Claims;
using IS119_CalibrationSystem.Data;
using IS119_CalibrationSystem.Models;

namespace IS119_CalibrationSystem.Services;

public interface IAuditLogService
{
    // Ghi một dòng vào NHATKYHEHTHONG. userId để trống thì lấy từ người đang đăng nhập.
    Task LogAsync(string hanhDong, string? tenBang = null, string? maDoiTuong = null,
        string? noiDung = null, string? userId = null);
}

public class AuditLogService(ApplicationDbContext db, IHttpContextAccessor accessor) : IAuditLogService
{
    public async Task LogAsync(string hanhDong, string? tenBang = null, string? maDoiTuong = null,
        string? noiDung = null, string? userId = null)
    {
        var http = accessor.HttpContext;
        userId ??= http?.User.FindFirstValue(ClaimTypes.NameIdentifier);

        db.NHATKYHEHTHONG.Add(new NHATKYHEHTHONG
        {
            UserId = userId,
            ThoiGian = DateTime.UtcNow,
            HanhDong = Cut(hanhDong, 100)!,
            TenBang = Cut(tenBang, 128),
            MaDoiTuong = Cut(maDoiTuong, 450),
            NoiDung = Cut(noiDung, 4000),
            DiaChiIP = Cut(http?.Connection.RemoteIpAddress?.ToString(), 45)
        });
        await db.SaveChangesAsync();
    }

    private static string? Cut(string? value, int max) =>
        value is null || value.Length <= max ? value : value[..max];
}
