# Rà soát và bàn giao IS119 — G4333

Đối chiếu `G4333_Tuan6.docx` (lược đồ BCNF mục 7) và `PhanCong_DoAn_IS119_G4333.docx`. Phạm vi hiện tại gồm đầy đủ luồng demo của đồ án.

## Phát hiện ban đầu và kết quả xử lý

| Hạng mục | Khi rà soát | Kết quả |
| --- | --- | --- |
| Identity, tài khoản, 3 role, audit, CRUD danh mục | Đã có | Kiểm tra lại quyền đọc/ghi, CSRF, khóa tài khoản, đổi role và invalidation phiên; thêm validation trạng thái NCC/chuẩn |
| THIETBI, QR, Excel | Đã có; 2 cảnh báo MVC1004 | Sửa tham số binding trùng `Model`; kiểm thử tạo/sửa/thanh lý/xóa, QR PNG/tra cứu/in, Excel 16 thiết bị |
| Chu kỳ và lịch | Chưa có Controller/View | Thêm CRUD, tự tạo chu kỳ trong transaction, chọn đúng một KTV/NCC hoạt động, chặn trùng ngày và thiết bị thanh lý |
| Kết quả và chuẩn sử dụng | Chưa có | Ghi/sửa/xóa trước khi cấp chứng chỉ; nhiều chuẩn; chặn chuẩn hết hạn/ngừng sử dụng; tự tính kết luận từ sai số và ngưỡng |
| Chứng chỉ và truy xuất | Chưa có | Upload PDF 5 MB, kiểm tra magic header, chỉ cấp kết quả Đạt, hạn không vượt chu kỳ; tải có phân quyền; thu hồi và giữ lịch sử |
| Cảnh báo tự động/email | Chỉ có giao diện xử lý | Thêm BackgroundService quét chuẩn/chứng chỉ/thiết bị; mã xác định chống trùng; MailKit, lưu trạng thái gửi và thử lại; skip/audit khi thiếu SMTP |
| Dashboard | Chưa có | Chart.js cục bộ, tỷ lệ kết quả, trạng thái thiết bị/cảnh báo; NguoiDung chỉ xem đơn vị mình |
| Seed | 10 dòng nghiệp vụ | 139 dòng seed cơ sở; sau quét tự động hiện 151 dòng nghiệp vụ |

## Thay đổi database

Migration `20261225042206_CompleteCalibrationWorkflow` kế tiếp `InitialCreate`, không xóa dữ liệu cũ:

- `KETQUA.GioiHanSaiSo` là `decimal(18,6)` để giữ ngưỡng đánh giá theo từng kết quả.
- `CANHBAO.EmailDaGuiLuc`, `EmailLanThuCuoi`, `EmailLoi` phục vụ gửi mail và thử lại.
- UNIQUE lịch `(MaTB, LoaiCongViec, NgayDuKien)`; CHECK đúng một KTV/NCC; CHECK chu kỳ 1–120 tháng.
- Giữ khóa kép BCNF, FK kép, UNIQUE mã QR/kết quả/chứng chỉ, CHECK đúng một đối tượng cảnh báo và `NoAction` cho mọi FK.

## Kiểm chứng đã thực hiện

- `dotnet build`: 0 warning, 0 error.
- Migration/update database thành công trên `LAPTOP-T3JR0RQM\SQLEXPRESS`, database `IS119_CalibrationSystem`.
- `node scripts/verify.mjs`: **129 kiểm tra HTTP/tích hợp đạt**, dùng database tạm riêng rồi xóa. Bao gồm đăng nhập 3 role, CSRF, phạm vi đơn vị, CRUD, khóa/đổi role có hiệu lực với phiên đang mở, luồng Đạt/Không đạt, kiểm tra chuẩn, upload hợp lệ/giả PDF/quá 5 MB, truy xuất, bảo vệ tệp, QR, Excel, audit, seed lặp, cảnh báo chống trùng, SMTP bỏ qua/gửi loopback/lỗi kết nối.
- Trình duyệt: Dashboard render biểu đồ và không ghi nhận lỗi JavaScript; chuỗi truy xuất đầy đủ; tải ảnh QR rồi quét ảnh bằng html5-qrcode đã mở đúng TB001.
- Camera vật lý trên điện thoại và máy chủ SMTP bên ngoài chưa được kiểm chứng; dùng HTTPS khi quét qua mạng LAN. SMTP thật cần cấu hình riêng. Không có email gửi ra ngoài trong quá trình kiểm thử.

## Dữ liệu bàn giao sau khởi động

| Bảng | Số dòng |
| --- | ---: |
| DONVI | 5 |
| NHACUNGCAP | 4 |
| NHANVIEN | 6 |
| THIETBI | 16 |
| CHUANDO | 8 |
| CHUKYHIEUCHUAN | 18 |
| LICHHIEUCHUAN | 24 |
| KETQUA | 16 |
| SUDUNGCHUAN | 20 |
| CHUNGCHI | 10 |
| CANHBAO | 24 |
| **Tổng nghiệp vụ** | **151** |

3 tài khoản và 3 role không tính vào tổng; audit tăng theo thao tác. Cảnh báo có thể tăng theo hạn và dữ liệu phát sinh. Seed không cập nhật đè bản ghi đã có và không đặt lại mật khẩu. PDF mẫu có ghi rõ DEMO, được tạo lúc seed, không đưa tệp upload vào Git.

## Kịch bản demo ngắn

1. Đăng nhập Admin xem Dashboard, danh mục, tài khoản và nhật ký. Đăng nhập Người dùng để thấy thiết bị/chứng chỉ giới hạn theo đơn vị.
2. Tạo thiết bị, xem/in QR, dùng trang Quét QR chọn ảnh vừa tải; xuất Excel.
3. Khai báo lịch cho cặp thiết bị/công việc chưa có chu kỳ, nhập chu kỳ và chọn KTV hoặc thuê ngoài.
4. Ghi kết quả bằng KTV, chọn chuẩn còn hạn; thử chuẩn CD007/CD008 để thấy bị chặn. Thay sai số/giới hạn để thấy kết luận tự động.
5. Với kết quả Đạt, upload PDF cấp chứng chỉ rồi mở Truy xuất. Với Không đạt, không thể cấp.
6. Quét hạn tại Dashboard, xem/đóng cảnh báo, kiểm tra Audit Log. Khi chưa cấu hình SMTP, cảnh báo vẫn lưu và audit có `EMAIL_BOQUA`.
