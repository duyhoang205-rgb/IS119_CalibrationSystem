namespace IS119_CalibrationSystem.Services;

public static class MaGenerator
{
    // Gợi ý mã kế tiếp, ví dụ prefix "DV" và đã có DV001, DV002 thì trả về DV003.
    public static string Next(string prefix, IEnumerable<string> existing, int width = 3)
    {
        var max = existing
            .Where(code => code.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .Select(code => int.TryParse(code[prefix.Length..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();
        return prefix + (max + 1).ToString("D" + width);
    }
}
