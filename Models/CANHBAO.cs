using System.ComponentModel.DataAnnotations;

namespace IS119_CalibrationSystem.Models;

public class CANHBAO
{
    [Required, StringLength(30)]
    public string MaCB { get; set; } = string.Empty;
    [Required, StringLength(100)]
    public string LoaiCanhBao { get; set; } = string.Empty;
    [DataType(DataType.Date)]
    public DateTime NgayDenHan { get; set; }
    [Required, StringLength(50)]
    public string MucDo { get; set; } = string.Empty;
    [Required, StringLength(50)]
    public string TrangThaiXuLy { get; set; } = "Chưa xử lý";
    [StringLength(30)]
    public string? MaTB { get; set; }
    [StringLength(30)]
    public string? MaChuan { get; set; }
    [StringLength(50)]
    public string? SoChungChi { get; set; }
    [Required, StringLength(30)]
    public string MaNV { get; set; } = string.Empty;
    public DateTime? EmailDaGuiLuc { get; set; }
    public DateTime? EmailLanThuCuoi { get; set; }
    [StringLength(1000)]
    public string? EmailLoi { get; set; }

    public THIETBI? ThietBi { get; set; }
    public CHUANDO? ChuanDo { get; set; }
    public CHUNGCHI? ChungChi { get; set; }
    public NHANVIEN NhanVien { get; set; } = null!;
}
