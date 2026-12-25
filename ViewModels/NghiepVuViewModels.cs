using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace IS119_CalibrationSystem.ViewModels;

public class ChuKyForm
{
    [Required, StringLength(30)] public string MaTB { get; set; } = "";
    [Required, StringLength(50)] public string LoaiCongViec { get; set; } = "Hiệu chuẩn";
    [Range(1, 120)] public int ChuKy { get; set; } = 12;
    public List<SelectListItem> ThietBis { get; set; } = [];
}

public class LichForm : ChuKyForm
{
    [Required, StringLength(30)] public string MaLich { get; set; } = "";
    [DataType(DataType.Date)] public DateTime NgayDuKien { get; set; } = DateTime.Today.AddDays(7);
    [StringLength(30)] public string? MaNV { get; set; }
    [StringLength(30)] public string? MaNCC_ThueNgoai { get; set; }
    public List<SelectListItem> NhanViens { get; set; } = [];
    public List<SelectListItem> NhaCungCaps { get; set; } = [];
}

public class KetQuaForm
{
    [Required, StringLength(30)] public string MaKQ { get; set; } = "";
    [Required, StringLength(30)] public string MaLich { get; set; } = "";
    [DataType(DataType.Date)] public DateTime NgayThucHien { get; set; } = DateTime.Today;
    [Range(typeof(decimal), "-999999999999", "999999999999")] public decimal GiaTriDo { get; set; }
    [Range(typeof(decimal), "-999999999999", "999999999999")] public decimal SaiSo { get; set; }
    [Range(typeof(decimal), "0.000001", "999999999999")] public decimal GioiHanSaiSo { get; set; } = 0.5m;
    [MinLength(1, ErrorMessage = "Chọn ít nhất một chuẩn tham chiếu.")] public string[] MaChuans { get; set; } = [];
    [StringLength(1000)] public string? GhiChu { get; set; }
    public List<SelectListItem> Lichs { get; set; } = [];
    public List<SelectListItem> Chuans { get; set; } = [];
}

public class ChungChiForm
{
    [Required, StringLength(50)] public string SoChungChi { get; set; } = "";
    [Required, StringLength(30)] public string MaKQ { get; set; } = "";
    [DataType(DataType.Date)] public DateTime NgayCap { get; set; } = DateTime.Today;
    [Range(1, 120)] public int HieuLucThang { get; set; } = 12;
    [Required(ErrorMessage = "Chọn tệp PDF chứng chỉ.")] public IFormFile? TepPdf { get; set; }
    public List<SelectListItem> KetQuas { get; set; } = [];
}

public class DashboardViewModel
{
    public int SoThietBi { get; set; }
    public int SoLichCho { get; set; }
    public int SoChungChi { get; set; }
    public int SoCanhBao { get; set; }
    public Dictionary<string, int> KetQuas { get; set; } = [];
    public Dictionary<string, int> ThietBis { get; set; } = [];
    public Dictionary<string, int> CanhBaos { get; set; } = [];
}
