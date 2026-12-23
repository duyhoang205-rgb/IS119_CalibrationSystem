using System.ComponentModel.DataAnnotations;

namespace IS119_CalibrationSystem.Models;

public class LICHHIEUCHUAN
{
    [Required, StringLength(30)]
    public string MaLich { get; set; } = string.Empty;
    [Required, StringLength(50)]
    public string LoaiCongViec { get; set; } = string.Empty;
    [DataType(DataType.Date)]
    public DateTime NgayDuKien { get; set; }
    [Required, StringLength(50)]
    public string TrangThai { get; set; } = "Chờ thực hiện";
    [Required, StringLength(30)]
    public string MaTB { get; set; } = string.Empty;
    [StringLength(30)]
    public string? MaNV { get; set; }
    [StringLength(30)]
    public string? MaNCC_ThueNgoai { get; set; }

    public THIETBI ThietBi { get; set; } = null!;
    public CHUKYHIEUCHUAN ChuKyHieuChuan { get; set; } = null!;
    public NHANVIEN? NhanVien { get; set; }
    public NHACUNGCAP? NhaCungCapThueNgoai { get; set; }
    public KETQUA? KetQua { get; set; }
}
