using System.ComponentModel.DataAnnotations;

namespace IS119_CalibrationSystem.Models;

public class KETQUA
{
    [Required, StringLength(30)]
    public string MaKQ { get; set; } = string.Empty;
    [DataType(DataType.Date)]
    public DateTime NgayThucHien { get; set; }
    public decimal GiaTriDo { get; set; }
    public decimal SaiSo { get; set; }
    public decimal GioiHanSaiSo { get; set; } = 0.5m;
    [Required, StringLength(50)]
    public string KetLuan { get; set; } = string.Empty;
    [Required, StringLength(30)]
    public string MaLich { get; set; } = string.Empty;

    public LICHHIEUCHUAN LichHieuChuan { get; set; } = null!;
    public CHUNGCHI? ChungChi { get; set; }
    public ICollection<SUDUNGCHUAN> SuDungChuans { get; set; } = new List<SUDUNGCHUAN>();
}
