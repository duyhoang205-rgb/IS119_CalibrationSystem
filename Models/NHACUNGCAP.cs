using System.ComponentModel.DataAnnotations;

namespace IS119_CalibrationSystem.Models;

public class NHACUNGCAP
{
    [Required, StringLength(30)]
    public string MaNCC { get; set; } = string.Empty;
    [Required, StringLength(200)]
    public string TenNCC { get; set; } = string.Empty;
    [StringLength(20)]
    public string? SDT { get; set; }
    [EmailAddress, StringLength(256)]
    public string? Email { get; set; }
    [StringLength(300)]
    public string? DiaChi { get; set; }
    [Required, StringLength(50)]
    public string TrangThai { get; set; } = "Hoạt động";

    public ICollection<THIETBI> ThietBis { get; set; } = new List<THIETBI>();
    public ICollection<CHUANDO> ChuanDos { get; set; } = new List<CHUANDO>();
    public ICollection<LICHHIEUCHUAN> LichHieuChuans { get; set; } = new List<LICHHIEUCHUAN>();
}
