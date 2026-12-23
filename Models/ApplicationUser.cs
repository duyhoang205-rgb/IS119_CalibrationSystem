using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace IS119_CalibrationSystem.Models;

public class ApplicationUser : IdentityUser
{
    [StringLength(30)]
    public string? MaNV { get; set; }
    [StringLength(30)]
    public string? MaDV { get; set; }

    public NHANVIEN? NhanVien { get; set; }
    public DONVI? DonVi { get; set; }
    public ICollection<NHATKYHEHTHONG> NhatKys { get; set; } = new List<NHATKYHEHTHONG>();
}
