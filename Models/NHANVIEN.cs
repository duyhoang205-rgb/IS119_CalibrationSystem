using System.ComponentModel.DataAnnotations;

namespace IS119_CalibrationSystem.Models;

public class NHANVIEN
{
    [Required, StringLength(30)]
    public string MaNV { get; set; } = string.Empty;
    [Required, StringLength(150)]
    public string HoTen { get; set; } = string.Empty;
    [Required, StringLength(100)]
    public string ChucVu { get; set; } = string.Empty;
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    public ICollection<LICHHIEUCHUAN> LichHieuChuans { get; set; } = new List<LICHHIEUCHUAN>();
    public ICollection<CANHBAO> CanhBaos { get; set; } = new List<CANHBAO>();
    public ICollection<ApplicationUser> TaiKhoans { get; set; } = new List<ApplicationUser>();
}
