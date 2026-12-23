using System.ComponentModel.DataAnnotations;

namespace IS119_CalibrationSystem.Models;

public class SUDUNGCHUAN
{
    [Required, StringLength(30)]
    public string MaKQ { get; set; } = string.Empty;
    [Required, StringLength(30)]
    public string MaChuan { get; set; } = string.Empty;
    [StringLength(1000)]
    public string? GhiChu { get; set; }

    public KETQUA KetQua { get; set; } = null!;
    public CHUANDO ChuanDo { get; set; } = null!;
}
