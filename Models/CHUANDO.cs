using System.ComponentModel.DataAnnotations;

namespace IS119_CalibrationSystem.Models;

public class CHUANDO
{
    [Required, StringLength(30)]
    public string MaChuan { get; set; } = string.Empty;
    [Required, StringLength(200)]
    public string TenChuan { get; set; } = string.Empty;
    [Required, StringLength(200)]
    public string PhamViDo { get; set; } = string.Empty;
    [DataType(DataType.Date)]
    public DateTime NgayHetHanHL { get; set; }
    [Required, StringLength(50)]
    public string TrangThai { get; set; } = "Khả dụng";
    [Required, StringLength(30)]
    public string MaNCC { get; set; } = string.Empty;

    public NHACUNGCAP NhaCungCap { get; set; } = null!;
    public ICollection<SUDUNGCHUAN> SuDungChuans { get; set; } = new List<SUDUNGCHUAN>();
    public ICollection<CANHBAO> CanhBaos { get; set; } = new List<CANHBAO>();
}
