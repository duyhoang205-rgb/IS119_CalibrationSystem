using System.Text;

namespace IS119_CalibrationSystem.Services;

public class PdfStorage(IWebHostEnvironment environment)
{
    public const long MaxBytes = 5 * 1024 * 1024;
    public async Task<string> SaveAsync(IFormFile file, CancellationToken token = default)
    {
        if (!string.Equals(Path.GetExtension(file.FileName), ".pdf", StringComparison.OrdinalIgnoreCase)
            || file.Length < 5 || file.Length > MaxBytes)
            throw new BusinessRuleException("Chỉ chấp nhận tệp PDF từ 5 byte đến 5 MB.");
        await using var input = file.OpenReadStream();
        var signature = new byte[5];
        await input.ReadExactlyAsync(signature, token);
        if (Encoding.ASCII.GetString(signature) != "%PDF-")
            throw new BusinessRuleException("Nội dung tệp không có chữ ký PDF hợp lệ.");
        var relative = $"/uploads/chungchi/{Guid.NewGuid():N}.pdf";
        var path = Resolve(relative)!;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
            await output.WriteAsync(signature, token);
            await input.CopyToAsync(output, token);
            if (output.Length > MaxBytes) throw new BusinessRuleException("Tệp PDF vượt quá 5 MB.");
        }
        catch { if (File.Exists(path)) File.Delete(path); throw; }
        return relative;
    }

    public string? Resolve(string? relative)
    {
        if (relative is null || !relative.StartsWith("/uploads/chungchi/", StringComparison.Ordinal)) return null;
        var name = relative["/uploads/chungchi/".Length..];
        if (name != Path.GetFileName(name) || name.Contains('\\') || !name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) return null;
        return Path.Combine(environment.WebRootPath, "uploads", "chungchi", name);
    }

    public void Delete(string? relative) { var path = Resolve(relative); if (path is not null && File.Exists(path)) File.Delete(path); }
}
