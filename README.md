# TruckLink – Hệ thống Kết nối Chủ hàng và Tài xế Xe tải

Ứng dụng web ASP.NET Core MVC kết nối **Chủ hàng (Shipper)** có nhu cầu vận chuyển hàng hóa với **Tài xế xe tải (Driver)** đã được xác minh, dưới sự kiểm duyệt và điều hành của **Quản trị viên (Admin)**.

---

## 1. Công nghệ & Môi trường

- **Nền tảng:** .NET 8.0 LTS (SDK `8.0.425` cố định qua `global.json`), ASP.NET Core MVC, Razor Views.
- **Giao diện:** HTML5, CSS3, JavaScript, Bootstrap 5 (Responsive Desktop / Tablet / Mobile), Chart.js 4.4, Leaflet 1.9.4 + bản đồ Esri / OpenTopoMap, định tuyến OSRM (km đường bộ thực tế) và chỉ đường Google Maps.
- **Cơ sở dữ liệu:** Microsoft SQL Server Express (`.\SQLEXPRESS`), Entity Framework Core 8 (Migrations).
- **Xác thực & Thời gian thực:** ASP.NET Core Identity (3 Roles: `Driver`, `Shipper`, `Admin`), ASP.NET Core SignalR.

---

## 2. Quy tắc Nghiệp vụ Cốt lõi

- Tài xế và phương tiện phải được Admin xác minh (`Verified`) trước khi nhận chuyến.
- Một tài xế có thể sở hữu nhiều phương tiện; **Loại xe**, **Tải trọng**, **Kiểu thùng** và **Container (20ft/40ft/45ft)** được quản lý độc lập.
- Một chuyến hàng chỉ có tối đa một tài xế nhận chính theo cơ chế **First-Come, First-Served (FCFS)**, chống nhận trùng đồng thời bằng Transaction + `RowVersion` + Filtered Unique Index `UX_Bookings_Shipment_Active`.
- Đối chiếu tương thích phương tiện (Matching) và kiểm tra phân quyền/quyền sở hữu (RBAC + Ownership Check) bắt buộc thực hiện tại Backend.
- Thông tin liên hệ chi tiết của tài xế chỉ hiển thị cho chủ hàng sở hữu chuyến sau khi chuyến được nhận thành công (`Assigned` trở đi).
- Theo dõi đầy đủ vòng đời 9 trạng thái chuyến hàng (`Open`, `Assigned`, `GoingToPickup`, `PickedUp`, `InTransit`, `Delivered`, `Completed`, `Cancelled`, `Disputed`) kèm lịch sử thay đổi và ảnh minh chứng.

---

## 3. Tiến độ Phát triển Theo Giai đoạn (11/11 Hoàn thành)

| Giai đoạn | Nội dung | Trạng thái |
| :---: | :--- | :--- |
| **1** | Phân tích nghiệp vụ, Use Case, Activity, ERD/CSDL, SRS & Cấu trúc chức năng | **Hoàn thành** |
| **2** | Khởi tạo ASP.NET Core MVC, cấu trúc thư mục, Layout & giao diện nền tảng | **Hoàn thành** |
| **3** | Thiết kế Entity, `ApplicationDbContext`, kết nối SQL Server, Migration & Seed danh mục | **Hoàn thành** |
| **4** | Đăng ký, Đăng nhập, Đăng xuất & Phân quyền Identity (3 Roles) | **Hoàn thành** |
| **5** | Phân hệ Driver: Dashboard, Hồ sơ, Giấy tờ bảo mật & Quản lý đa phương tiện | **Hoàn thành** |
| **6** | Phân hệ Shipper: Dashboard, Hồ sơ, Đăng chuyến & Quản lý chuyến | **Hoàn thành** |
| **7** | Marketplace Tìm kiếm, Lọc đa tiêu chí & Matching xe cho Tài xế | **Hoàn thành** |
| **8** | Nghiệp vụ Nhận chuyến FCFS, chống đồng thời & hiển thị thông tin tài xế | **Hoàn thành** |
| **9** | Quản lý quá trình vận chuyển (9 trạng thái, ảnh bàn giao, đánh giá, khiếu nại) | **Hoàn thành** |
| **10** | Trang Quản trị Admin (Thống kê Chart.js, Kiểm duyệt, Danh mục xe, Khiếu nại, Audit Log) | **Hoàn thành** |
| **11** | SignalR thời gian thực, Kiểm thử E2E, Bảo mật, Tối ưu & Tài liệu Triển khai | **Hoàn thành** |

---

## 4. Tóm tắt Những gì Đã Thực hiện Qua 11 Giai đoạn

1. **Giai đoạn 1 – Phân tích & Thiết kế:** Tài liệu tổng quan, SRS (16 Business Rules), Use Case, 8 Activity Diagram, thiết kế CSDL 16 bảng + cấu trúc chức năng trong `Documentation/01..06`.
2. **Giai đoạn 2 – Khởi tạo Project & UI Nền tảng:** Cố định `.NET 8.0 LTS`, tạo `TruckLink.sln` / `TruckLink.csproj`, cấu trúc 3 `Areas`, Layout & 5 trang nền tảng Bootstrap 5 Responsive.
3. **Giai đoạn 3 – CSDL SQL Server:** 10 Enum, 16 Entity, `ApplicationDbContext` với Fluent API (`DeleteBehavior.Restrict`, `RowVersion`, Filtered Unique Index), Migration `InitialCreate` (23 bảng, 39 FK) & Seed danh mục chuẩn (không seed mật khẩu Admin yếu).
4. **Giai đoạn 4 – Authentication & RBAC:** ASP.NET Core Identity (mật khẩu mạnh, Lockout, Cookie `HttpOnly`, CSRF), đăng ký Driver/Shipper (cấm tự đăng ký Admin), `AdminBootstrapper` qua `user-secrets`, tạo `TruckLink.Tests`.
5. **Giai đoạn 5 – Phân hệ Driver & Phương tiện:** `IFileStorageService` (magic bytes, lưu giấy tờ ngoài `wwwroot`), `FilesController` phân quyền, Driver Dashboard, Hồ sơ & Quản lý đa phương tiện tách độc lập loại xe/thùng/tải trọng/container.
6. **Giai đoạn 6 – Phân hệ Shipper & Đăng chuyến:** Shipper Dashboard 6 KPI, Hồ sơ doanh nghiệp/cá nhân, `ShipmentsController` (đăng chuyến 3 nhóm trường, danh mục 63 tỉnh, lọc, sửa khi `Open`, hủy kèm lý do, ẩn SĐT tài xế trước khi nhận).
7. **Giai đoạn 7 – Marketplace & Backend Matching:** `IVehicleMatchingService` (SQL `EXISTS` + kiểm tra chi tiết kích thước/thùng/tải trọng/container) và `MarketplaceController` phân trang, lọc đa tiêu chí, sắp xếp.
8. **Giai đoạn 8 – Nhận chuyến FCFS & Thông báo:** `IBookingService` (Transaction + `RowVersion` + `UX_Bookings_Shipment_Active`), `INotificationService`, `NotificationsController`, `TripsController` và mở thông tin tài xế cho Shipper sau khi nhận thành công.
9. **Giai đoạn 9 – Quá trình Vận chuyển, Đánh giá & Khiếu nại:** `IShipmentLifecycleService` thực thi ma trận 9 trạng thái, tải ảnh minh chứng nhận/giao hàng, Shipper nghiệm thu `Completed`, đánh giá 1–5 sao (`ReviewsController`) và báo cáo tranh chấp (`ComplaintsController`).
10. **Giai đoạn 10 – Quản trị Admin:** Dashboard 8 KPI + biểu đồ Chart.js, kiểm duyệt & khóa Tài xế/Chủ hàng/Xe, quản lý danh mục xe mở rộng, giám sát/hủy chuyến, xử lý khiếu nại và ghi `AdminAuditLogs`.
11. **Giai đoạn 11 – SignalR, Kiểm thử & Triển khai:** `TruckLinkHub` đẩy thông báo realtime (chuyến mới phù hợp, nhận chuyến, đổi trạng thái, kiểm duyệt) kèm Toast UI; kiểm thử tự động (`TruckLink.Tests`), kiểm thử E2E trình duyệt Desktop & Mobile **0 lỗi**, build Release **0 cảnh báo**, bổ sung [07-Architecture-And-Deployment.md](Documentation/07-Architecture-And-Deployment.md) & [08-User-Guide-And-Testing.md](Documentation/08-User-Guide-And-Testing.md).
12. **Tích hợp Bản đồ & Định tuyến Đường bộ (Leaflet + OSRM + Google Maps):** Chủ hàng có thể định vị GPS hiện tại, tìm kiếm địa điểm (`MapController` proxy ArcGIS Geocoding / Nominatim) hoặc bấm/kéo thả ghim trực tiếp trên bản đồ nền Esri / OpenTopoMap; hệ thống gọi OSRM tự động vẽ lộ trình đường bộ thực tế kiểu Grab, tính chính xác số km & thời gian di chuyển, lưu vào CSDL và hiển thị trên Marketplace kèm nút mở chỉ đường từng chặng trên Google Maps.
13. **Nâng cấp Giao diện 3 Phân hệ (Command Center & Master-Detail Portal):** Thiết kế mới đồng bộ cho **Admin** (Command Center 4 cột KPI, biểu đồ đường hiệu suất, bản đồ giám sát lộ trình đội xe, donut tổng quan, chế độ Sáng/Tối) và **Tài xế / Chủ hàng** (bố cục Master-Detail 3 vùng: danh sách đơn/chuyến trực quan kèm dòng thời gian điểm dừng, chi tiết thông số vận chuyển song song bản đồ OSRM, cập nhật tiến độ & chế độ Sáng/Tối).

---

## 5. Cấu trúc Thư mục Dự án

```text
DALN/
├── .gitignore
├── global.json                                 # Cố định .NET SDK 8.0.425 LTS
├── TruckLink.sln                               # Solution chính
├── README.md
├── Documentation/                              # Tài liệu phân tích, thiết kế, triển khai & kiểm thử (01..08)
├── TruckLink/
│   ├── Areas/
│   │   ├── Driver/                             # Dashboard, Profile, Vehicles, Marketplace, Trips
│   │   ├── Shipper/                            # Dashboard, Profile, Shipments, Reviews, Complaints
│   │   └── Admin/                              # Dashboard (Chart.js), Drivers, Shippers, Vehicles, VehicleCatalog, Shipments, Complaints, AuditLogs
│   ├── Constants/                              # AppRoles, VietnamProvinces, CargoTypes
│   ├── Controllers/                            # HomeController, AccountController, FilesController, NotificationsController, MapController
│   ├── Data/                                   # ApplicationDbContext, Configurations, Migrations, SeedData, AdminBootstrapper
│   ├── Helpers/                                # ShipmentStatusHelper, MapHelper
│   ├── Hubs/                                   # TruckLinkHub (SignalR)
│   ├── Models/                                 # Entities (16) & Enums (10)
│   ├── Services/                               # FileStorage, VehicleMatching, Booking, ShipmentLifecycle, Notification, AuditLog
│   ├── ViewComponents/                         # AdminSidebarViewComponent, PortalSidebarViewComponent
│   ├── ViewModels/
│   ├── Views/
│   ├── wwwroot/                                # css, js (site.js, realtime.js, shipment-map.js), images/*.svg, lib (bootstrap, chartjs, signalr, leaflet)
│   └── Program.cs
└── TruckLink.Tests/                            # 20 bài kiểm thử tích hợp & concurrency (Phase 4 → Map/OSRM)
```

---

## 6. Hướng dẫn Cài đặt, Chạy, Kiểm thử & Publish

```powershell
# 1. Cấu hình chuỗi kết nối & tài khoản Admin bảo mật (User Secrets)
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=TruckLinkDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;" --project TruckLink/TruckLink.csproj
dotnet user-secrets set "AdminSeed:Email" "admin@trucklink.vn" --project TruckLink/TruckLink.csproj
dotnet user-secrets set "AdminSeed:Password" "TruckLink@2026!Admin" --project TruckLink/TruckLink.csproj
dotnet user-secrets set "AdminSeed:FullName" "Quản trị viên TruckLink" --project TruckLink/TruckLink.csproj

# 2. Tạo/cập nhật cơ sở dữ liệu SQL Server
dotnet ef database update --project TruckLink/TruckLink.csproj

# 3. Chạy kiểm thử tự động (sử dụng DB riêng TruckLinkDb_Test)
dotnet test TruckLink.sln

# 4. Chạy website cục bộ và mở Chrome tại http://localhost:5080
dotnet run --project TruckLink/TruckLink.csproj --urls http://localhost:5080

# 5. Đóng gói Publish Production
dotnet publish TruckLink/TruckLink.csproj -c Release -o ./publish
```

### Tài khoản Demo (Môi trường phát triển cục bộ)

- **Đường dẫn đăng nhập chung:** `http://localhost:5080/Account/Login` *(hệ thống tự điều hướng về đúng phân hệ theo vai trò sau khi đăng nhập)*

| Vai trò | Email | Mật khẩu | Ghi chú |
| :--- | :--- | :--- | :--- |
| **Quản trị viên (Admin)** | `admin@trucklink.vn` | `TruckLink@2026!Admin` | Khởi tạo tự động qua `AdminBootstrapper` từ User Secrets |
| **Chủ hàng (Shipper)** | `demo_shipper_753128@trucklink.vn` | `DemoPass123` | Tài khoản demo trên DB cục bộ (có thể tự đăng ký mới tại `/Account/Register?role=Shipper`) |
| **Tài xế (Driver)** | `demo_driver_753128@trucklink.vn` | `DemoPass123` | Đã duyệt hồ sơ & có sẵn 2 xe đã duyệt trên DB cục bộ (hoặc đăng ký mới tại `/Account/Register?role=Driver`) |

> **Lưu ý bảo mật:** Tài khoản Admin được khởi tạo tự động qua `AdminBootstrapper` từ User Secrets hoặc biến môi trường (`AdminSeed__Email`, `AdminSeed__Password`, `AdminSeed__FullName`). Vui lòng đổi sang mật khẩu mạnh khác khi triển khai môi trường Production hoặc nếu công khai repository.
