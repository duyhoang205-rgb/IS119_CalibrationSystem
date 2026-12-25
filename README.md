# IS119 Calibration System — G4333

ASP.NET Core MVC (.NET 8), EF Core 8, SQL Server, Identity và Bootstrap 5. [Báo cáo rà soát/bàn giao](docs/BAN_GIAO.md) có kết quả kiểm chứng và thống kê dữ liệu.

## Chạy ứng dụng

Cần .NET 8 SDK và SQL Server Express với Windows Authentication. `appsettings.json` mặc định:

```text
Server=.\SQLEXPRESS;Database=IS119_CalibrationSystem;Trusted_Connection=True;TrustServerCertificate=True
```

Nếu dùng instance khác, sửa `DefaultConnection` hoặc đặt biến môi trường `ConnectionStrings__DefaultConnection`. Có thể dùng `(localdb)\MSSQLLocalDB` khi máy đã cài LocalDB.

```powershell
dotnet tool restore
dotnet restore
dotnet build
dotnet ef database update
dotnet run --launch-profile http
```

Mở **http://localhost:5224**. Môi trường Development tự áp dụng migration còn thiếu và seed khi `SeedData:Enabled=true`; Production không tự seed/migrate. Source đã có `InitialCreate` và `CompleteCalibrationWorkflow`; máy clone về không tạo lại hai migration này. EF Core và công cụ `dotnet-ef` cùng phiên bản 8.0.34.

Trên Windows, dừng phiên `dotnet run` bằng Ctrl+C trước khi build hoặc chạy migration để tránh file EXE đang bị khóa.

| Email / username | Role | Mật khẩu demo | Liên kết |
| --- | --- | --- | --- |
| admin@example.com | Admin | Demo@123456 | NV001 |
| ktv@example.com | KyThuatVien | Demo@123456 | NV002 |
| user@example.com | NguoiDung | Demo@123456 | DV001 |

Mật khẩu mẫu chỉ dùng cho phát triển/demo. Seed chạy lặp không nhân bản hoặc đặt lại mật khẩu của tài khoản có sẵn.

## Chức năng

- Identity: đăng nhập/đăng xuất, khóa 15 phút sau 5 lần sai, Admin tạo/khóa/mở/đổi vai trò. Khóa/đổi role làm phiên cũ mất hiệu lực. Nhật ký thao tác và lọc theo hành động/bảng/ngày.
- CRUD đơn vị, NCC, nhân viên, chuẩn đo. Admin quản lý ba danh mục đầu; KTV được đọc và quản lý chuẩn đo. Xóa bản ghi có tham chiếu được chặn.
- Thiết bị: CRUD, thanh lý, sinh QR, tải/in nhãn, quét camera/ảnh/nhập mã bằng html5-qrcode, xuất Excel bằng ClosedXML. Người dùng thường chỉ truy cập thiết bị của đơn vị mình.
- Chu kỳ và lịch: chu kỳ tính bằng tháng, tự tạo chu kỳ nếu thiếu, chặn trùng thiết bị/công việc/ngày, chỉ chọn một KTV hoặc NCC hoạt động. Không sửa/hủy/xóa lịch đã có kết quả.
- Kết quả: chọn một/nhiều chuẩn khả dụng còn hạn, ghi giá trị đo/sai số/giới hạn. Tự đánh giá **Đạt nếu |SaiSo| ≤ GioiHanSaiSo**. Giới hạn mặc định 0.5 là giá trị minh họa, cần nhập theo quy trình thiết bị và cùng đơn vị với sai số. Kết quả đã có chứng chỉ không được sửa/xóa.
- Chứng chỉ: chỉ cấp cho kết quả Đạt và chưa có chứng chỉ; PDF đúng đuôi/nội dung, tối đa 5 MB. Hạn = ngày cấp + số tháng hiệu lực, không dài hơn chu kỳ. Thu hồi giữ nguyên lịch sử. Người dùng xem/tải chứng chỉ thuộc đơn vị mình.
- Truy xuất: chứng chỉ → kết quả → lịch/thiết bị/đơn vị → chuẩn/NCC → KTV hoặc NCC thuê ngoài.
- BackgroundService: quét hạn lúc khởi động và mỗi giờ, mặc định trước 30 ngày; sinh cảnh báo đúng một đối tượng và không trùng khi quét lại. Admin có nút Quét hạn ngay; Admin/KTV xử lý/đóng cảnh báo.
- Dashboard: số thiết bị, lịch chờ, chứng chỉ, cảnh báo; biểu đồ kết quả, trạng thái thiết bị và xử lý cảnh báo. Người dùng chỉ thấy số liệu đơn vị mình.

Chart.js 4.4.8 và html5-qrcode được lưu cục bộ trong `wwwroot/lib`, demo không phụ thuộc CDN. Chart.js dùng [tích hợp script UMD](https://www.chartjs.org/docs/latest/getting-started/integration.html); giấy phép đi kèm thư viện.

## SMTP và cảnh báo

Mặc định `Smtp:Enabled=false`. Khi SMTP thiếu/tắt, ứng dụng vẫn lưu cảnh báo và ghi log/audit `EMAIL_BOQUA`. Khi gửi lỗi, lưu lỗi/thời điểm thử; lần quét sau thử lại nếu đã qua 30 phút. Email đã gửi không gửi lại. Người nhận được cấu hình bằng `Smtp:To`.

Cấu hình qua biến môi trường, không commit mật khẩu SMTP:

```powershell
$env:Smtp__Enabled = "true"
$env:Smtp__Host = "smtp.example.com"
$env:Smtp__Port = "587"
$env:Smtp__Security = "StartTls"
$env:Smtp__UserName = "tai-khoan-smtp"
$env:Smtp__Password = "mat-khau-smtp-cua-ban"
$env:Smtp__From = "sender@example.com"
$env:Smtp__To = "recipient@example.com"
dotnet run --launch-profile http
```

`Security` hỗ trợ `StartTls`, `SslOnConnect` (thường cổng 465) và `None` (chỉ dành cho SMTP thử nghiệm cục bộ). Chỉnh `CanhBao:DaysAhead`/`IntervalSeconds` trong cấu hình nếu cần. SMS nằm ngoài phạm vi bản này; demo dùng email và thông báo trong web.

## Dữ liệu và tệp

Giữ 11 bảng BCNF; `ChuKy` chỉ nằm trong `CHUKYHIEUCHUAN`, lịch tham chiếu FK kép. `ApplicationUser` lưu tại `TAIKHOAN`, liên kết tùy chọn nhân viên/đơn vị. Bổ sung ngưỡng đánh giá tại KETQUA và metadata email tại CANHBAO. Mọi FK dùng `NoAction`.

Seed cơ sở có 139 dòng nghiệp vụ tiếng Việt; khi bàn giao sau quét hạn có **151 dòng**: DONVI 5, NHACUNGCAP 4, NHANVIEN 6, THIETBI 16, CHUANDO 8, CHUKYHIEUCHUAN 18, LICHHIEUCHUAN 24, KETQUA 16, SUDUNGCHUAN 20, CHUNGCHI 10, CANHBAO 24. Có 10 kết quả Đạt, 6 Không đạt, chuẩn CD007 hết hạn và CD008 ngừng sử dụng. Số cảnh báo có thể tăng theo thời gian.

PDF lưu tại `wwwroot/uploads/chungchi/`, tên ngẫu nhiên; URL static bị chặn, tải qua `ChungChi/Tep` có phân quyền. Tệp upload được gitignore; PDF mẫu DEMO tự tạo lúc seed. Nhật ký dùng UTC, ngày nghiệp vụ dùng SQL `date`.

Camera trình duyệt yêu cầu localhost hoặc HTTPS; khi demo bằng điện thoại qua LAN, dùng hostname/IP truy cập được và HTTPS tin cậy. Có thể dùng quét ảnh hoặc nhập mã nếu chưa có camera.

## Kiểm thử lại

```powershell
dotnet build
node scripts/verify.mjs
dotnet ef migrations has-pending-model-changes
sqlcmd -S .\SQLEXPRESS -d IS119_CalibrationSystem -E -C -i scripts/count-data.sql
```

`verify.mjs` cần Node.js 20+ và `sqlcmd`; không cần npm install. Bộ kiểm thử tạo database riêng tên `IS119_Smoke_*`, khởi động app trên cổng tạm, chạy **129 kiểm tra HTTP/tích hợp**, bắt email bằng SMTP loopback rồi xóa database/tệp upload thử nghiệm. Không sửa database bàn giao và không gửi mail ra ngoài. Đặt `IS119_SQL_SERVER` nếu instance kiểm thử khác `.\SQLEXPRESS`.
