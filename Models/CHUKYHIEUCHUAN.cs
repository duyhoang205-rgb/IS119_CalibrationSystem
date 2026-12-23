using System.ComponentModel.DataAnnotations;

namespace IS119_CalibrationSystem.Models;

public class CHUKYHIEUCHUAN
{
    [Required, StringLength(30)]
    public string MaTB { get; set; } = string.Empty;
    [Required, StringLength(50)]
    public string LoaiCongViec { get; set; } = string.Empty;
    // Chu kỳ tính theo tháng, chỉ lưu tại bảng này theo lược đồ BCNF.
    [Range(1, int.MaxValue)]
    public int ChuKy { get; set; }

    public THIETBI ThietBi { get; set; } = null!;
    public ICollection<LICHHIEUCHUAN> LichHieuChuans { get; set; } = new List<LICHHIEUCHUAN>();
}
