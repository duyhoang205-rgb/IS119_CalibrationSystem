using System.ComponentModel.DataAnnotations;

namespace IS119_CalibrationSystem.ViewModels;

public class TaiKhoanItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty;
    public string LienKet { get; set; } = string.Empty;
    public bool BiKhoa { get; set; }
    public bool LaTaiKhoanHienTai { get; set; }
}

public class TaiKhoanCreateViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ."), StringLength(256)]
    [Display(Name = "Email đăng nhập")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu tối thiểu 8 ký tự.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu nhập lại không khớp.")]
    [Display(Name = "Nhập lại mật khẩu")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn vai trò.")]
    [Display(Name = "Vai trò")]
    public string VaiTro { get; set; } = "NguoiDung";

    [Display(Name = "Nhân viên liên kết")]
    public string? MaNV { get; set; }

    [Display(Name = "Đơn vị liên kết")]
    public string? MaDV { get; set; }
}
