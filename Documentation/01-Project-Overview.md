# Tài liệu Tổng quan Dự án – TruckLink

> **Phiên bản:** 1.0 (Giai đoạn 1 – Phân tích & Thiết kế)  
> **Hệ thống:** TruckLink – Nền tảng kết nối chủ hàng và tài xế xe tải  
> **Ngăn xếp công nghệ:** .NET 8.0 LTS • ASP.NET Core MVC • Razor Views • Bootstrap 5 • SQL Server Express (`.\SQLEXPRESS`) • Entity Framework Core 8 • ASP.NET Core Identity • SignalR

---

## 1. Tổng quan Dự án TruckLink

### 1.1. Bối cảnh và Bài toán
Trong thực tế vận tải hàng hóa tại Việt Nam, việc kết nối giữa **Chủ hàng (Shipper)** có nhu cầu gửi hàng liên tỉnh/nội tỉnh và **Tài xế xe tải (Driver)** thường diễn ra thủ công qua điện thoại, hội nhóm mạng xã hội hoặc qua nhiều tầng trung gian môi giới. Cách làm truyền thống này gây ra nhiều bất cập:

- Khó kiểm chứng thông tin pháp lý, giấy phép lái xe, giấy đăng kiểm và tình trạng thực tế của phương tiện.
- Tài xế khó tìm được chuyến hàng phù hợp chính xác với tải trọng, kích thước thùng và kiểu thùng xe (mui bạt, thùng kín, đông lạnh, container 20ft/40ft...).
- Chủ hàng mất nhiều thời gian tìm xe, thiếu công cụ theo dõi tiến độ giao nhận minh bạch theo thời gian thực.
- Xảy ra tình trạng nhận trùng đơn hoặc thiếu cơ chế giải quyết tranh chấp khi phát sinh sự cố vận chuyển.

### 1.2. Mục tiêu của TruckLink
**TruckLink** được xây dựng dưới dạng một ứng dụng web hiện đại theo kiến trúc **ASP.NET Core MVC**, hướng tới giải quyết triệt để các vấn đề trên với 4 mục tiêu trọng tâm:

1. **Kết nối trực tiếp & chính xác:** Tự động đối chiếu yêu cầu chuyến hàng (loại xe, tải trọng tối thiểu, kiểu thùng, kích thước, container) với thông số phương tiện đã được xác minh của tài xế ngay tại tầng nghiệp vụ Backend.
2. **Minh bạch & An toàn:** Chỉ tài xế và phương tiện đã được Admin kiểm duyệt hợp lệ mới đủ điều kiện nhận chuyến; thông tin liên hệ chi tiết của tài xế được bảo vệ và chỉ mở cho chủ hàng sau khi chuyến được nhận thành công.
3. **Nhận chuyến công bằng, không xung đột:** Áp dụng cơ chế **First-Come, First-Served (FCFS)** kết hợp giao dịch cơ sở dữ liệu (Transaction) và kiểm soát đồng thời (`RowVersion` + Unique Filtered Index) để bảo đảm một chuyến hàng chỉ có tối đa một tài xế nhận chính.
4. **Theo dõi xuyên suốt & Thời gian thực:** Quản lý chặt chẽ vòng đời 9 trạng thái chuyến hàng kèm ảnh minh chứng giao hàng, đồng thời cập nhật thông báo tức thì qua **SignalR**.

---

## 2. Phân tích Nghiệp vụ 3 Nhóm Người dùng (+ Khách vãng lai)

Hệ thống phân định rõ 3 nhóm tài khoản có phân quyền (Role-Based Access Control – RBAC) và 1 vai trò khách chưa đăng nhập (`Guest`).

### 2.1. Guest (Khách truy cập chưa đăng nhập)
- **Mục tiêu:** Tìm hiểu nền tảng TruckLink trước khi đăng ký tham gia.
- **Chức năng:**
  - Xem trang chủ giới thiệu dịch vụ, lợi ích cho Tài xế và Chủ hàng, quy trình hoạt động.
  - Xem trang Giới thiệu, trang Liên hệ.
  - Chọn đăng ký tài khoản với vai trò **Tài xế (Driver)** hoặc **Chủ hàng (Shipper)** (không có quyền đăng ký Admin).
  - Đăng nhập vào hệ thống.

### 2.2. Driver (Tài xế xe tải)
- **Mục tiêu:** Tìm chuyến hàng phù hợp với các phương tiện mình sở hữu, nhận chuyến nhanh chóng và cập nhật tiến độ vận chuyển thuận tiện ngay trên điện thoại khi đang di chuyển.
- **Đặc thù sử dụng:** Ưu tiên giao diện **Mobile-first**, nút bấm lớn, thao tác ít bước, tải nhanh, có bộ lọc theo tuyến đường và xe sẵn có.
- **Danh sách đầy đủ chức năng của Driver:**
  1. **Xác thực & Tài khoản:** Đăng ký tài khoản Driver (họ tên, SĐT, email, mật khẩu), đăng nhập, ghi nhớ đăng nhập an toàn, đăng xuất.
  2. **Dashboard Tài xế:** Xem lời chào, trạng thái xác minh tài khoản, số chuyến đang thực hiện, số chuyến đã hoàn thành, danh sách chuyến hàng mới phù hợp xe, thông báo mới nhất và điều hướng nhanh tới hồ sơ/phương tiện.
  3. **Quản lý Hồ sơ & Giấy tờ xác minh:** Xem/cập nhật họ tên, ảnh đại diện, SĐT, địa chỉ, số CMND/CCCD, số GPLX, hạng bằng, ngày hết hạn, kinh nghiệm; tải lên giấy tờ tùy thân/bằng lái để Admin duyệt; theo dõi trạng thái xác minh (`Chờ xác minh`, `Đã xác minh`, `Bị từ chối`, `Bị khóa`) và lý do nếu bị từ chối.
  4. **Quản lý Đa phương tiện (Multiple Vehicles):**
     - Thêm nhiều phương tiện cho cùng một tài xế.
     - Khai báo độc lập các thuộc tính: biển số xe, **loại phương tiện** (xe tải, xe đầu kéo, xe container...), **tải trọng** (1 tấn, 2 tấn, 5 tấn, 8 tấn, 10 tấn...), **kiểu thùng** (mui bạt, thùng kín, cánh dơi, đông lạnh, xe sàn, xe ben...), **kích thước & thể tích thùng**, **cấu hình Container 20 feet / 40 feet**, hãng/năm sản xuất.
     - Tải lên hình ảnh xe, giấy đăng ký xe, giấy đăng kiểm.
     - Xem chi tiết, chỉnh sửa, xóa mềm (khi không đang chạy chuyến) và theo dõi trạng thái kiểm duyệt từng xe.
  5. **Tìm kiếm & Lọc chuyến hàng (Marketplace):**
     - Xem danh sách chuyến ở trạng thái `Open` có phân trang, sắp xếp theo giá cước hoặc thời gian đăng.
     - Lọc theo Tỉnh/Thành phố đi – đến, tải trọng, kiểu thùng, loại xe, giá cước, ngày lấy hàng, loại hàng hóa.
     - Chế độ gợi ý/lọc tự động **chỉ các chuyến phù hợp với ít nhất một phương tiện đã được duyệt** của tài xế (kiểm tra tại Backend).
     - Xem chi tiết chuyến hàng (hàng hóa, điểm bốc/dỡ, thời gian, giá cước, yêu cầu phương tiện, ghi chú).
  6. **Nhận chuyến (FCFS):** Chọn phương tiện hợp lệ để nhấn **Nhận chuyến**; nhận phản hồi rõ ràng khi thành công hoặc khi chuyến đã bị người khác nhận trước / xe không đủ điều kiện.
  7. **Quản lý Quá trình Vận chuyển:**
     - Xem danh sách chuyến đang thực hiện và lịch sử chuyến đã chạy.
     - Chuyển trạng thái tuần tự theo quy trình: `Assigned` → `GoingToPickup` → `PickedUp` → `InTransit` → `Delivered`.
     - Tải ảnh xác nhận lấy hàng / giao hàng và ghi chú sự cố nếu phát sinh.
  8. **Thông báo & Tương tác:** Nhận thông báo realtime qua SignalR (chuyến mới phù hợp, kết quả duyệt hồ sơ/xe, thay đổi từ chủ hàng/Admin); gửi khiếu nại sự cố; xem đánh giá từ chủ hàng.

### 2.3. Shipper (Chủ hàng cá nhân / doanh nghiệp)
- **Mục tiêu:** Đăng nhu cầu vận chuyển rõ ràng, tìm được tài xế uy tín có phương tiện phù hợp, theo dõi hành trình và minh chứng giao hàng đến khi hoàn tất.
- **Đặc thù sử dụng:** Giao diện quản lý dạng bảng và thẻ trực quan trên máy tính/tablet/điện thoại, quản lý nhiều chuyến song song, lọc theo trạng thái và ngày.
- **Danh sách đầy đủ chức năng của Shipper:**
  1. **Xác thực & Tài khoản:** Đăng ký tài khoản Shipper (họ tên hoặc tên doanh nghiệp, SĐT, email, địa chỉ, mật khẩu), đăng nhập, đăng xuất.
  2. **Dashboard Chủ hàng:** Thống kê trực quan tổng số chuyến đã đăng và phân bổ theo từng nhóm trạng thái (đang tìm tài xế, đã có tài xế, đang vận chuyển, hoàn thành, đã hủy).
  3. **Quản lý Hồ sơ Chủ hàng:** Xem và chỉnh sửa thông tin cá nhân/doanh nghiệp, loại hình (cá nhân/doanh nghiệp), mã số thuế, SĐT, địa chỉ, thông tin xác minh.
  4. **Đăng chuyến hàng mới:** Nhập đầy đủ 3 nhóm dữ liệu:
     - *Thông tin hàng hóa:* tên hàng, loại hàng, mô tả, số lượng, khối lượng, kích thước, thể tích, ảnh hàng hóa.
     - *Thông tin vận chuyển:* tỉnh/thành & địa chỉ lấy hàng, tỉnh/thành & địa chỉ giao hàng, thời gian lấy hàng, thời gian giao dự kiến, giá cước đề xuất, ghi chú.
     - *Yêu cầu phương tiện:* loại xe, tải trọng tối thiểu, kiểu thùng xe, kích thước thùng tối thiểu, kích thước Container (20ft/40ft nếu cần), yêu cầu đặc biệt.
  5. **Quản lý Danh sách Chuyến:**
     - Xem danh sách chuyến của riêng mình, lọc theo ngày và trạng thái.
     - Xem chi tiết chuyến, chỉnh sửa thông tin khi chuyến còn ở trạng thái `Open` (chưa có tài xế nhận), hủy chuyến khi đủ điều kiện.
  6. **Xem Thông tin Tài xế được gán:** Chỉ sau khi chuyến được nhận thành công (`Assigned` trở đi), xem họ tên tài xế, ảnh đại diện, SĐT liên hệ, biển số xe, loại xe, tải trọng, kiểu thùng và trạng thái xác minh.
  7. **Theo dõi Vận chuyển & Xác nhận Hoàn thành:**
     - Xem dòng thời gian lịch sử thay đổi trạng thái (`ShipmentStatusHistories`) và ảnh minh chứng nhận/giao hàng do tài xế tải lên.
     - Xác nhận **Hoàn thành (`Completed`)** khi chuyến đang ở trạng thái `Delivered`.
     - Báo cáo sự cố / gửi khiếu nại (`Disputed`) khi hàng hóa có vấn đề.
  8. **Đánh giá & Thông báo:** Đánh giá tài xế (1–5 sao + nhận xét) sau khi chuyến hoàn thành; nhận thông báo realtime qua SignalR ngay khi có tài xế nhận chuyến hoặc cập nhật trạng thái.

### 2.4. Admin (Quản trị viên hệ thống)
- **Mục tiêu:** Bảo đảm chất lượng tài xế, phương tiện và tính minh bạch toàn sàn; xử lý sự cố/khiếu nại và duy trì danh mục chuẩn hóa.
- **Đặc thù sử dụng:** Trung tâm điều hành quản trị (Admin Portal) bảo vệ chặt chẽ bằng Role `Admin`, có biểu đồ thống kê, bảng lọc nâng cao và nhật ký kiểm toán.
- **Danh sách đầy đủ chức năng của Admin:**
  1. **Quản lý Tài khoản Admin:** Không cho tự đăng ký; tạo qua cơ chế quản trị an toàn (CLI / Seed bảo mật theo cấu hình môi trường).
  2. **Dashboard Quản trị:** Theo dõi các chỉ số tổng hợp (tổng tài xế, tổng chủ hàng, tổng phương tiện, tổng chuyến hàng, chuyến đang tìm xe, đang vận chuyển, hoàn thành, hồ sơ/xe chờ xác minh) kèm biểu đồ thống kê theo thời gian.
  3. **Kiểm duyệt & Quản lý Tài xế:** Tìm kiếm, xem hồ sơ chi tiết, kiểm tra giấy tờ (`DriverDocuments`), duyệt (`Verified`) hoặc từ chối (`Rejected` kèm lý do), khóa/mở khóa tài khoản tài xế (`Suspended`).
  4. **Quản lý Chủ hàng:** Xem danh sách, hồ sơ doanh nghiệp/cá nhân, kiểm duyệt xác minh, khóa/mở khóa tài khoản vi phạm, theo dõi lịch sử đăng chuyến.
  5. **Kiểm duyệt & Quản lý Phương tiện:** Xem danh sách xe, kiểm tra ảnh xe + giấy đăng ký + giấy đăng kiểm, duyệt/từ chối phương tiện, khóa phương tiện vi phạm hoặc hết hạn đăng kiểm.
  6. **Quản lý Danh mục Phương tiện:** Thêm, sửa, bật/tắt danh mục **Loại phương tiện** (`VehicleTypes`), **Kiểu thùng xe** (`VehicleBodyTypes`) và **Mức tải trọng tham khảo** (`LoadCapacities`).
  7. **Giám sát Chuyến hàng:** Xem toàn bộ chuyến trên hệ thống, tìm kiếm/lọc theo trạng thái, xem thông tin chủ hàng & tài xế, kiểm tra toàn bộ `ShipmentStatusHistories`, can thiệp hủy hoặc khóa chuyến khi có căn cứ vi phạm.
  8. **Xử lý Khiếu nại & Kiểm toán:** Xem chi tiết khiếu nại, người gửi, chuyến liên quan và bằng chứng; cập nhật kết quả xử lý (`Resolved` / `Rejected`) kèm ghi chú; mọi thao tác quản trị quan trọng đều được ghi vào `AdminAuditLogs`.

---

## 3. Kiến trúc Công nghệ & Cấu trúc Dự án

### 3.1. Công nghệ và Môi trường (Đã chốt)
| Thành phần | Công nghệ / Phiên bản | Ghi chú triển khai |
| :--- | :--- | :--- |
| Framework & Runtime | **.NET 8.0 LTS** (SDK `8.0.425`) | Dùng `global.json` để cố định SDK 8.0 LTS trên máy có cài song song .NET 11.0 |
| Web Architecture | **ASP.NET Core MVC** + **Razor Views** | Phân tách theo `Areas` (`Driver`, `Shipper`, `Admin`) + ViewModels riêng |
| Giao diện | **HTML5, CSS3, JavaScript, Bootstrap 5** | Thiết kế responsive, hỗ trợ thao tác di động cho tài xế |
| Cơ sở dữ liệu | **SQL Server Express** (`.\SQLEXPRESS`) | Quản lý schema qua **Entity Framework Core 8 Migrations** |
| Xác thực & Phân quyền | **ASP.NET Core Identity** | Hash mật khẩu chuẩn PBKDF2, Cookie Auth an toàn, 3 Roles |
| Thời gian thực | **ASP.NET Core SignalR** | Đẩy thông báo nhận chuyến, chuyến mới phù hợp, cập nhật trạng thái |

### 3.2. Sơ đồ Kiến trúc Phân tầng MVC

```mermaid
flowchart TD
    UI["Trình duyệt Client (Desktop / Tablet / Mobile)"]
    MVC["Tầng Trình diễn (Areas: Driver, Shipper, Admin + Controllers + Views + Hubs)"]
    SEC["Bảo mật (Identity Auth, RBAC Authorize, AntiForgery, Ownership Check)"]
    SVC["Tầng Nghiệp vụ (Services: Matching, Booking FCFS, Shipment Lifecycle, Audit, Notification)"]
    EF["Tầng Dữ liệu (ApplicationDbContext - EF Core 8 + Migrations)"]
    DB[("SQL Server Express - .\\SQLEXPRESS")]
    FS[("Lưu trữ Tệp (wwwroot/uploads công khai & App_Data/private-docs bảo mật)")]

    UI -->|"HTTPS / Razor Form / SignalR WebSocket"| MVC
    MVC --> SEC
    SEC --> SVC
    SVC --> EF
    EF --> DB
    SVC --> FS
```

### 3.3. Cấu trúc Thư mục Dự kiến (từ Giai đoạn 2)

```text
TruckLink/
├── Documentation/                  # Tài liệu phân tích, thiết kế, SRS, ERD (Giai đoạn 1)
├── Areas/
│   ├── Driver/                     # Phân hệ Tài xế (Dashboard, Profile, Vehicles, Marketplace, Trips)
│   ├── Shipper/                    # Phân hệ Chủ hàng (Dashboard, Profile, Shipments, Reviews, Complaints)
│   └── Admin/                      # Phân hệ Quản trị (Dashboard, Drivers, Shippers, Vehicles, Catalog, Shipments, Complaints)
├── Controllers/                    # HomeController, AccountController, NotificationsController, FilesController
├── Models/                         # Các Entity nghiệp vụ + Enum + ApplicationUser
├── ViewModels/                     # ViewModel tách biệt cho từng màn hình/form
├── Data/                           # ApplicationDbContext, Configurations (Fluent API), Migrations, DbSeeder
├── Services/                       # Interfaces & Implementations nghiệp vụ thuần túy
├── Hubs/                           # TruckLinkHub (SignalR)
├── Views/                          # Layout chung, trang chủ, giới thiệu, liên hệ, auth, partials
├── wwwroot/                        # css, js, images, lib (Bootstrap 5), uploads (ảnh công khai đã kiểm duyệt)
├── App_Data/                       # private-docs (giấy tờ CCCD, GPLX, đăng ký/đăng kiểm bảo vệ qua Controller)
├── Program.cs
├── appsettings.json
└── README.md
```

---

## 4. Định hướng Thiết kế Giao diện (UI/UX)

- **Bảng màu chủ đạo:**
  - Xanh Navy đậm (`#0F2942` / `#132E4A`): Header, Sidebar, tiêu đề chính, tạo cảm giác tin cậy chuẩn ngành logistics.
  - Xanh Dương (`#1D6FE8` / `#2563EB`): Nút hành động chính (CTA), trạng thái đang hoạt động, liên kết.
  - Trắng & Xám nhạt (`#FFFFFF`, `#F4F7FB`): Nền nội dung sạch sẽ, dễ đọc số liệu vận đơn.
  - Màu trạng thái ngữ nghĩa: Xanh lá (Hoàn thành / Đã duyệt), Vàng cam (Chờ duyệt / Đang lấy hàng), Đỏ (Từ chối / Khóa / Khiếu nại).
- **Trải nghiệm theo vai trò:**
  - **Driver:** Card chuyến hàng tối giản thông tin cốt lõi, nút "Nhận chuyến" và "Cập nhật trạng thái" kích thước lớn (`min-height: 44px`) tối ưu cho màn hình điện thoại cảm ứng.
  - **Shipper:** Bố cục form đăng chuyến chia 3 phần rõ ràng (Hàng hóa – Vận chuyển – Yêu cầu xe), bảng theo dõi trạng thái kèm thanh tiến trình trực quan.
  - **Admin:** Dashboard thẻ KPI + biểu đồ + bảng dữ liệu có tìm kiếm/lọc và modal xác nhận thao tác nhạy cảm kèm ô nhập lý do bắt buộc.

---

## 5. Lộ trình Triển khai 11 Giai đoạn

| Giai đoạn | Nội dung chính | Trạng thái |
| :--- | :--- | :--- |
| **Giai đoạn 1** | Phân tích nghiệp vụ, Use Case, Activity, ERD/CSDL, SRS & Cấu trúc chức năng | **Đang thực hiện / Hoàn tất** |
| **Giai đoạn 2** | Khởi tạo ASP.NET Core MVC, cấu trúc thư mục, Layout, Trang chủ/Giới thiệu/Liên hệ/Auth UI | Chưa triển khai |
| **Giai đoạn 3** | Thiết kế Entity, `ApplicationDbContext`, cấu hình SQL Server, Migration & Seed danh mục | Chưa triển khai |
| **Giai đoạn 4** | Đăng ký Driver/Shipper, Đăng nhập, Đăng xuất, ASP.NET Core Identity & Phân quyền 3 Role | Chưa triển khai |
| **Giai đoạn 5** | Phân hệ Driver: Dashboard, Hồ sơ, Giấy tờ, Đăng ký & Quản lý đa phương tiện | Chưa triển khai |
| **Giai đoạn 6** | Phân hệ Shipper: Dashboard, Hồ sơ, Đăng chuyến (3 nhóm trường), Quản lý/Sửa/Hủy chuyến | Chưa triển khai |
| **Giai đoạn 7** | Marketplace Tìm kiếm & Lọc chuyến cho Tài xế (Backend Matching + Phân trang) | Chưa triển khai |
| **Giai đoạn 8** | Nghiệp vụ Nhận chuyến FCFS (Transaction + `RowVersion` chống trùng) & Mở thông tin tài xế | Chưa triển khai |
| **Giai đoạn 9** | Quản lý quá trình vận chuyển (9 trạng thái, ảnh giao hàng, lịch sử trạng thái, hoàn thành) | Chưa triển khai |
| **Giai đoạn 10** | Trang Quản trị Admin: Thống kê, Kiểm duyệt Tài xế/Chủ hàng/Xe, Giám sát chuyến & Khiếu nại | Chưa triển khai |
| **Giai đoạn 11** | Tích hợp SignalR, Rà soát UI/UX, Kiểm thử toàn diện, Bảo mật, Hiệu năng & Triển khai | Chưa triển khai |
