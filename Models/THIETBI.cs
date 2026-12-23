using System.ComponentModel.DataAnnotations;

namespace IS119_CalibrationSystem.Models;

public class THIETBI
{
    [Required, StringLength(30)]
    public string MaTB { get; set; } = string.Empty;
    [Required, StringLength(200)]
    public string TenTB { get; set; } = string.Empty;
    [Required, StringLength(100)]
    public string Model { get; set; } = string.Empty;
    [Required, StringLength(100)]
    public string SoSerial { get; set; } = string.Empty;
    [Required, StringLength(200)]
    public string MaQR { get; set; } = string.Empty;
    [Required, StringLength(50)]
    public string TrangThai { get; set; } = "Đang sử dụng";
    [Required, StringLength(30)]
    public string MaDV { get; set; } = string.Empty;
    [Required, StringLength(30)]
    public string MaNCC { get; set; } = string.Empty;

    public DONVI DonVi { get; set; } = null!;
    public NHACUNGCAP NhaCungCap { get; set; } = null!;
    public ICollection<CHUKYHIEUCHUAN> ChuKyHieuChuans { get; set; } = new List<CHUKYHIEUCHUAN>();
    public ICollection<LICHHIEUCHUAN> LichHieuChuans { get; set; } = new List<LICHHIEUCHUAN>();
    public ICollection<CANHBAO> CanhBaos { get; set; } = new List<CANHBAO>();
}
