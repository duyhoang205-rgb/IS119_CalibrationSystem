using System.ComponentModel.DataAnnotations;

namespace IS119_CalibrationSystem.Models;

public class NHATKYHEHTHONG
{
    public long MaNK { get; set; }
    [StringLength(450)]
    public string? UserId { get; set; }
    // Nhật ký lưu thời gian UTC.
    public DateTime ThoiGian { get; set; } = DateTime.UtcNow;
    [Required, StringLength(100)]
    public string HanhDong { get; set; } = string.Empty;
    [StringLength(128)]
    public string? TenBang { get; set; }
    [StringLength(450)]
    public string? MaDoiTuong { get; set; }
    [StringLength(4000)]
    public string? NoiDung { get; set; }
    [StringLength(45)]
    public string? DiaChiIP { get; set; }

    public ApplicationUser? TaiKhoan { get; set; }
}
