# IS119 Calibration System — G4333

ASP.NET Core MVC (.NET 8), EF Core 8, SQL Server và Bootstrap 5.

## Bước 1 đã triển khai

- 11 bảng BCNF theo mục 7 của `G4333_Tuan6.docx`; `ChuKy` chỉ ở `CHUKYHIEUCHUAN` (đơn vị: tháng).
- `ApplicationUser : IdentityUser` lưu tại `TAIKHOAN`, liên kết tùy chọn `NHANVIEN`/`DONVI`; các bảng Identity phụ giữ tên mặc định.
- `NHATKYHEHTHONG` chuẩn bị lưu người thao tác, thời gian UTC, hành động, bảng, mã đối tượng, nội dung và IP. Chưa tích hợp ghi log nghiệp vụ.
- Khóa kép, FK kép, UNIQUE, hai CHECK SQL Server và `NoAction` cho mọi FK.
- Navbar và sidebar Bootstrap 5 responsive. Các mục chức năng chưa triển khai được vô hiệu hóa.
- Chưa tạo Controller/View CRUD hoặc giao diện đăng nhập. Identity đã đăng ký dịch vụ, xác thực và phân quyền để phát triển tiếp.

## Chạy trên máy phát triển

Cần .NET 8 SDK và SQL Server Express với Windows Authentication. Cấu hình mặc định trong `appsettings.json`:

```text
Server=.\SQLEXPRESS;Database=IS119_CalibrationSystem;Trusted_Connection=True;TrustServerCertificate=True
```

Có thể thay `Server` bằng `(localdb)\MSSQLLocalDB` hoặc instance khác trên máy; ghi đè qua user secrets hoặc biến môi trường `ConnectionStrings__DefaultConnection` nếu cần.

```powershell
dotnet tool restore
dotnet restore
dotnet build
dotnet ef database update
dotnet run --launch-profile http
```

Migration `InitialCreate` đã lưu trong source; máy clone về chỉ chạy `database update`, không tạo lại migration này. `dotnet-ef` cục bộ ghim cùng phiên bản EF Core 8.0.34.

Trong Development, khi `SeedData:Enabled=true`, ứng dụng áp dụng migration còn thiếu và seed theo mã cố định. Chạy lại không nhân bản bản ghi hay đặt lại mật khẩu. Seed gồm 1 đơn vị, 1 NCC, 2 nhân viên, 1 chuẩn đo, 1 thiết bị, 2 chu kỳ, 2 lịch (nội bộ và thuê ngoài), 3 role và 3 tài khoản:

| Username / Email | Role | Liên kết |
| --- | --- | --- |
| admin@example.com | Admin | NV001 |
| ktv@example.com | KyThuatVien | NV002 |
| user@example.com | NguoiDung | DV001 |

Mật khẩu demo chung: `Demo@123456`, cấu hình tại `appsettings.Development.json`. Đây là tài khoản mẫu phát triển. Production không tự migrate/seed; khi triển khai, quản lý tài khoản và mật khẩu riêng.

Các mã nghiệp vụ là chuỗi tối đa 30 ký tự (`SoChungChi`: 50); số đo và sai số dùng `decimal(18,6)`. Ngày nghiệp vụ lưu SQL `date`; thời gian nhật ký lưu UTC `datetime2`. `MaNV` của `CANHBAO` bắt buộc theo lược đồ; ba FK đối tượng cảnh báo là tùy chọn nhưng CHECK buộc đúng một đối tượng. CHECK lịch cho phép **ít nhất một** người thực hiện đúng yêu cầu Bước 1, kể cả trường hợp có cả nhân viên và NCC.
