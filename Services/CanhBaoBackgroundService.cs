using System.Data;
using System.Security.Cryptography;
using System.Text;
using IS119_CalibrationSystem.Data;
using IS119_CalibrationSystem.Models;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace IS119_CalibrationSystem.Services;

public class SmtpOptions
{
    public bool Enabled { get; set; }
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string Security { get; set; } = "StartTls";
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
    public string From { get; set; } = "";
    public string To { get; set; } = "";
}

public class CanhBaoScanner(ApplicationDbContext db, IConfiguration configuration,
    IAuditLogService audit, ILogger<CanhBaoScanner> logger)
{
    public async Task<int> ScanAsync(CancellationToken token = default)
    {
        var today = DateTime.Today;
        var until = today.AddDays(Math.Clamp(configuration.GetValue("CanhBao:DaysAhead", 30), 1, 365));
        var responsible = await db.NHANVIEN.OrderBy(x => x.MaNV).Select(x => x.MaNV).FirstOrDefaultAsync(token);
        if (responsible is null) { logger.LogWarning("Không có nhân viên để gán cảnh báo. Bỏ qua lượt quét."); return 0; }
        var candidates = new List<CANHBAO>();
        var standards = await db.CHUANDO.AsNoTracking().Where(x => x.NgayHetHanHL <= until && x.TrangThai != "Ngừng sử dụng").ToListAsync(token);
        foreach (var standard in standards) candidates.Add(Make("Chuẩn đo hết hạn hiệu lực", standard.NgayHetHanHL, responsible, maChuan: standard.MaChuan));
        var certs = await db.CHUNGCHI.Where(x => x.NgayHetHan <= until && x.TrangThai != "Đã thu hồi").ToListAsync(token);
        foreach (var cert in certs)
        {
            if (cert.NgayHetHan < today) cert.TrangThai = "Hết hiệu lực";
            candidates.Add(Make("Chứng chỉ hết hạn", cert.NgayHetHan, responsible, soChungChi: cert.SoChungChi));
        }
        var devices = await db.CHUKYHIEUCHUAN.AsNoTracking().Include(x => x.ThietBi)
            .Where(x => x.ThietBi.TrangThai != "Đã thanh lý" && x.ThietBi.TrangThai != "Ngừng sử dụng")
            .Select(x => new { x.MaTB, x.LoaiCongViec, x.ChuKy,
                Last = x.LichHieuChuans.Where(l => l.KetQua != null).Select(l => (DateTime?)l.KetQua!.NgayThucHien).Max(),
                Next = x.LichHieuChuans.Where(l => l.TrangThai == "Chờ thực hiện").Select(l => (DateTime?)l.NgayDuKien).Min() }).ToListAsync(token);
        foreach (var device in devices)
        {
            var due = device.Last?.AddMonths(device.ChuKy) ?? device.Next;
            if (due is not null && due <= until) candidates.Add(Make("Thiết bị đến hạn " + device.LoaiCongViec.ToLowerInvariant(), due.Value, responsible, maTB: device.MaTB));
        }
        var created = 0;
        await using (var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token))
        {
            foreach (var candidate in candidates)
            {
                var existing = await db.CANHBAO.FirstOrDefaultAsync(x => x.MaCB == candidate.MaCB, token);
                if (existing is null) { db.CANHBAO.Add(candidate); created++; }
                else if (existing.TrangThaiXuLy != "Đã xử lý") existing.MucDo = candidate.MucDo;
            }
            await db.SaveChangesAsync(token);
            if (created > 0) await audit.LogAsync("QUET_HAN", "CANHBAO", null, $"Tự động tạo {created} cảnh báo trong {until:dd/MM/yyyy}");
            await transaction.CommitAsync(token);
        }
        var smtp = configuration.GetSection("Smtp").Get<SmtpOptions>() ?? new SmtpOptions();
        if (!smtp.Enabled || string.IsNullOrWhiteSpace(smtp.Host) || !MailboxAddress.TryParse(smtp.From, out _) || !MailboxAddress.TryParse(smtp.To, out _))
        {
            logger.LogInformation("SMTP chưa cấu hình hoặc đang tắt; giữ cảnh báo trong web, không gửi email.");
            if (created > 0) await audit.LogAsync("EMAIL_BOQUA", "CANHBAO", null, "Chưa cấu hình SMTP. Cảnh báo vẫn được lưu trong ứng dụng.");
            return created;
        }
        var retryBefore = DateTime.UtcNow.AddMinutes(-30);
        var pending = await db.CANHBAO.Where(x => x.EmailDaGuiLuc == null && x.TrangThaiXuLy != "Đã xử lý"
            && (x.EmailLanThuCuoi == null || x.EmailLanThuCuoi < retryBefore)).OrderBy(x => x.NgayDenHan).Take(50).ToListAsync(token);
        foreach (var alert in pending)
        {
            alert.EmailLanThuCuoi = DateTime.UtcNow;
            try
            {
                var message = new MimeMessage();
                message.From.Add(MailboxAddress.Parse(smtp.From)); message.To.Add(MailboxAddress.Parse(smtp.To));
                message.Subject = $"[IS119] {alert.LoaiCanhBao} - {alert.MaTB ?? alert.MaChuan ?? alert.SoChungChi}";
                message.Body = new TextPart("plain") { Text = $"Mã cảnh báo: {alert.MaCB}\nĐến hạn: {alert.NgayDenHan:dd/MM/yyyy}\nMức độ: {alert.MucDo}\nVui lòng đăng nhập IS119 để xem và xử lý." };
                using var client = new SmtpClient { Timeout = 10000 };
                var security = smtp.Security switch { "SslOnConnect" => SecureSocketOptions.SslOnConnect, "None" => SecureSocketOptions.None, _ => SecureSocketOptions.StartTls };
                await client.ConnectAsync(smtp.Host, smtp.Port, security, token);
                if (!string.IsNullOrWhiteSpace(smtp.UserName)) await client.AuthenticateAsync(smtp.UserName, smtp.Password, token);
                await client.SendAsync(message, token); await client.DisconnectAsync(true, token);
                alert.EmailDaGuiLuc = DateTime.UtcNow; alert.EmailLoi = null;
                await db.SaveChangesAsync(token);
                await audit.LogAsync("EMAIL_DAGUI", "CANHBAO", alert.MaCB, "Đã gửi email cảnh báo.");
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                alert.EmailLoi = "Không gửi được email. Kiểm tra cấu hình/kết nối SMTP; hệ thống sẽ thử lại sau 30 phút.";
                await db.SaveChangesAsync(token);
                logger.LogWarning("Gửi email cảnh báo {MaCB} thất bại ({ErrorType}); sẽ thử lại sau.", alert.MaCB, ex.GetType().Name);
            }
        }
        return created;
    }
    private static CANHBAO Make(string type, DateTime due, string responsible, string? maTB = null, string? maChuan = null, string? soChungChi = null)
    {
        var identity = $"{type}|{maTB}|{maChuan}|{soChungChi}|{due:yyyy-MM-dd}";
        return new CANHBAO { MaCB = "AUTO" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)))[..24],
            LoaiCanhBao = type, NgayDenHan = due.Date, MucDo = due.Date < DateTime.Today ? "Cao" : due.Date <= DateTime.Today.AddDays(7) ? "Cao" : "Trung bình",
            TrangThaiXuLy = "Chưa xử lý", MaNV = responsible, MaTB = maTB, MaChuan = maChuan, SoChungChi = soChungChi };
    }
}

public class CanhBaoBackgroundService(IServiceScopeFactory scopeFactory, IConfiguration configuration,
    ILogger<CanhBaoBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("CanhBao:Enabled", true)) return;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Clamp(configuration.GetValue("CanhBao:IntervalSeconds", 3600), 10, 86400)));
        do
        {
            try { await using var scope = scopeFactory.CreateAsyncScope(); await scope.ServiceProvider.GetRequiredService<CanhBaoScanner>().ScanAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex) { logger.LogError(ex, "Quét cảnh báo thất bại; ứng dụng tiếp tục chạy và sẽ thử lại."); }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
