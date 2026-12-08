# Hướng dẫn Sử dụng theo Vai trò & Báo cáo Kiểm thử – TruckLink

> **Phiên bản:** 1.0 (Hoàn thiện Giai đoạn 11)

---

## 1. Hướng dẫn Sử dụng theo 3 Nhóm Người dùng

### 1.1. Chủ hàng (`Shipper`)
1. **Đăng ký & Hồ sơ:** Truy cập `/Account/Register?role=Shipper`, điền Họ tên/Tên doanh nghiệp, SĐT, Email, Địa chỉ và Mật khẩu; cập nhật thêm Mã số thuế hoặc ảnh đại diện tại **Hồ sơ Chủ hàng**.
2. **Đăng chuyến hàng:** Vào **Quản lý Chuyến hàng → Đăng chuyến mới**, điền 3 nhóm: Thông tin hàng hóa (tên, loại hàng, khối lượng, ảnh), Thông tin vận chuyển (Tỉnh/TP và địa chỉ lấy/giao, thời gian, giá cước), Yêu cầu phương tiện (loại xe, kiểu thùng, tải trọng tối thiểu, container 20ft/40ft/45ft nếu cần).
3. **Quản lý & Xem tài xế:** Chỉ sửa được chuyến khi ở trạng thái `Open`. Sau khi có tài xế nhận chuyến thành công (`Assigned`), phần **Thông tin tài xế đảm nhận** trên trang chi tiết sẽ hiển thị Họ tên, ảnh, SĐT, biển số xe và tải trọng.
4. **Nghiệm thu & Đánh giá:** Khi tài xế cập nhật `Đã giao hàng`, kiểm tra ảnh minh chứng bàn giao và nhấn **Xác nhận hoàn thành**, sau đó gửi đánh giá 1–5 sao hoặc mở modal **Báo cáo sự cố / Khiếu nại** nếu phát sinh vấn đề.

### 1.2. Tài xế (`Driver`)
1. **Đăng ký & Nộp hồ sơ:** Đăng ký tại `/Account/Register?role=Driver`, cập nhật CCCD, số/hạng/hạn GPLX và tải ảnh giấy tờ tại **Hồ sơ & Giấy tờ**.
2. **Đăng ký nhiều phương tiện:** Vào **Quản lý Phương tiện → Thêm phương tiện**, nhập biển số, chọn độc lập Loại xe, Kiểu thùng, Tải trọng, kích thước thùng, Container 20ft/40ft/45ft và nộp ảnh giấy đăng ký, đăng kiểm.
3. **Tìm & Nhận chuyến:** Sau khi Admin duyệt tài xế và xe (`Đã xác minh`), vào **Tìm chuyến (Marketplace)**, lọc theo tuyến tỉnh/thành, tải trọng, kiểu thùng hoặc bật **Chỉ hiện chuyến phù hợp với xe đã duyệt của tôi**, vào chi tiết và nhấn **Nhận chuyến ngay**.
4. **Cập nhật vận chuyển (tối ưu điện thoại):** Mở **Chuyến của tôi → Chi tiết**, nhấn lần lượt các nút lớn: *Xác nhận đang đến lấy hàng → Xác nhận đã lấy hàng → Bắt đầu vận chuyển → Xác nhận đã giao hàng* (tải ảnh minh chứng giao hàng).

### 1.3. Quản trị viên (`Admin`)
1. **Đăng nhập:** Sử dụng tài khoản Admin được khởi tạo từ cấu hình bảo mật (`AdminSeed`) tại `/Account/Login`.
2. **Dashboard & Biểu đồ:** Theo dõi 8 chỉ số KPI và 2 biểu đồ thống kê theo thời gian/trạng thái.
3. **Kiểm duyệt & Giám sát:** Duyệt/Từ chối/Khóa **Tài xế**, **Chủ hàng** và **Phương tiện** (xem giấy tờ qua `/Files/...`); quản lý mở rộng danh mục **Loại xe, Kiểu thùng & Tải trọng**; giám sát chuyến hàng, xử lý **Khiếu nại** và tra cứu **Nhật ký Kiểm toán (`AdminAuditLogs`)**.

---

## 2. Tổng hợp Kết quả Kiểm thử Hệ thống

### 2.1. Kiểm thử Tự động Tích hợp (`TruckLink.Tests` trên SQL Server `TruckLinkDb_Test`)
- **Tổng số ca kiểm thử:** **17/17 Passed** (0 Failed, 0 Skipped).

| Bộ kiểm thử | Phạm vi kiểm chứng | Số ca | Kết quả |
| :--- | :--- | :---: | :---: |
| `Phase4AuthTests` | Đăng ký Driver/Shipper, chặn tự đăng ký Admin, Đăng nhập đúng/sai, Đăng xuất, phân quyền 3 Role | 5 | Pass |
| `Phase5DriverVehicleTests` | Cập nhật hồ sơ Driver, upload giấy tờ bảo mật, đa phương tiện (Container 40ft), chặn sửa/xóa/xem xe người khác | 2 | Pass |
| `Phase6ShipperShipmentTests` | Tạo/sửa/hủy chuyến Shipper, kiểm tra dữ liệu thiếu & ngày giao hợp lệ, chặn Shipper khác truy cập | 2 | Pass |
| `Phase7MarketplaceTests` | Lọc Marketplace đa điều kiện & Backend loại trừ xe 5T trước đơn ≥ 10T / xe thùng kín trước đơn đông lạnh | 1 | Pass |
| `Phase8BookingConcurrencyTests` | **4 tài xế nhận cùng 1 chuyến đồng thời (`Task.WhenAll`)** chỉ 1 thành công; kiểm tra lỗi nghiệp vụ & mở SĐT sau khi nhận | 2 | Pass |
| `Phase9LifecycleTests` | Vòng đời 9 trạng thái (`Open → Completed`), ảnh bàn giao, chặn nhảy cóc, đánh giá 5 sao, báo cáo tranh chấp `Disputed` | 2 | Pass |
| `Phase10AdminTests` | Duyệt Driver/Vehicle, thêm danh mục thùng xe, giải quyết khiếu nại `Disputed`, lưu `AdminAuditLogs`, chặn user thường | 1 | Pass |
| `Phase11SignalRAndSecurityTests` | Thông báo chuyến mới chỉ gửi Driver đã duyệt khớp xe, bảo mật SignalR `/hubs/trucklink/negotiate`, bảo vệ CSRF | 2 | Pass |

### 2.2. Kiểm thử Trực quan End-to-End trên Trình duyệt & Responsive
- **Môi trường:** `http://localhost:5080` kết nối SQL Server Express (`TruckLinkDb`).
- **Luồng E2E thực tế:** Đăng ký Shipper → Đăng chuyến `TL-20261208-4B033D` (`Hàng E2E Hà Nội Đà Nẵng`) → Đăng ký Driver → Thêm xe `51E21897` → Admin xem Dashboard Chart.js & duyệt Driver + Xe → Driver lọc Marketplace & nhận chuyến → Cập nhật đủ 4 bước tới `Đã giao hàng` → Shipper kiểm tra hiển thị SĐT/biển số tài xế, xác nhận `Hoàn thành`, đánh giá 5 sao và kiểm tra 5 thông báo tại `/Notifications`.
- **Responsive & Giao diện:** Kiểm tra tại Desktop (`1280×800`) và Mobile (`390×844`, bao gồm menu Offcanvas `#dashMobileSidebar`) — **0 lỗi console**, **0 HTTP 4xx/5xx**, **0 tràn ngang**.
