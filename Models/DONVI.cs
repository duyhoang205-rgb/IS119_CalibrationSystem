using System.ComponentModel.DataAnnotations;

namespace IS119_CalibrationSystem.Models;

public class DONVI
{
    [Required, StringLength(30)]
    public string MaDV { get; set; } = string.Empty;
    [Required, StringLength(200)]
    public string TenDV { get; set; } = string.Empty;
    [Required, StringLength(150)]
    public string NguoiPhuTrach { get; set; } = string.Empty;
    [StringLength(20)]
    public string? SDT { get; set; }
    [EmailAddress, StringLength(256)]
    public string? Email { get; set; }
    [StringLength(300)]
    public string? DiaChi { get; set; }

    public ICollection<THIETBI> ThietBis { get; set; } = new List<THIETBI>();
    public ICollection<ApplicationUser> TaiKhoans { get; set; } = new List<ApplicationUser>();
}
