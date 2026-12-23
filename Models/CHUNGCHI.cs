using System.ComponentModel.DataAnnotations;

namespace IS119_CalibrationSystem.Models;

public class CHUNGCHI
{
    [Required, StringLength(50)]
    public string SoChungChi { get; set; } = string.Empty;
    [DataType(DataType.Date)]
    public DateTime NgayCap { get; set; }
    [DataType(DataType.Date)]
    public DateTime NgayHetHan { get; set; }
    [StringLength(500)]
    public string? TepDinhKem { get; set; }
    [Required, StringLength(50)]
    public string TrangThai { get; set; } = "Còn hiệu lực";
    [Required, StringLength(30)]
    public string MaKQ { get; set; } = string.Empty;

    public KETQUA KetQua { get; set; } = null!;
    public ICollection<CANHBAO> CanhBaos { get; set; } = new List<CANHBAO>();
}
