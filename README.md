# TruckLink – Hệ thống Quản trị Công ty Vận tải (TMS)

Ứng dụng web ASP.NET Core MVC vận hành theo **Mô hình Công ty Vận tải sở hữu đội xe (Model A – Trucking Company TMS)** với quy mô khởi tạo **50+ tài xế nhân viên (`TX-001`..`TX-050`) và 50+ xe tải / container các loại** tại 6 bãi xe trên toàn quốc, kết nối trực tiếp **Khách hàng / Chủ hàng (Shipper)**, **Điều phối viên (Dispatcher)**, **Tài xế nhân viên (Driver)** và **Quản trị viên (Admin)**.

---

## 1. Công nghệ & Môi trường

- **Nền tảng:** .NET 8.0 LTS (SDK `8.0.425` cố định qua `global.json`), ASP.NET Core MVC, Razor Views.
- **Giao diện:** HTML5, CSS3, JavaScript, Bootstrap 5 (Responsive Desktop / Tablet / Mobile + Dark Mode), Chart.js 4.4, Leaflet 1.9.4 + bản đồ Esri / OpenTopoMap, định tuyến OSRM (km đường bộ thực tế) và chỉ đường Google Maps.
- **Cơ sở dữ liệu:** Microsoft SQL Server Express (`.\SQLEXPRESS`), Entity Framework Core 8 (Migrations).
- **Xác thực & Thời gian thực:** ASP.NET Core Identity (4 Roles: `Admin`, `Dispatcher`, `Driver`, `Shipper`), ASP.NET Core SignalR.

---

## 2. Quy tắc Nghiệp vụ Cốt lõi (Model A TMS)

- **Sở hữu đội xe công ty:** Công ty sở hữu toàn bộ đội xe (50+ xe tải từ 1T đến 30T, đông lạnh, cánh dơi, xe ben, đầu kéo, Container 20ft/40ft; hỗ trợ gán tài xế cố định hoặc xe dự phòng dùng chung `DriverId = null`).
- **Tài khoản nội bộ & đăng ký công khai:** Cổng `/Account/Register` chỉ cho phép **Khách hàng (`Shipper`)** tự đăng ký. Tài khoản Tài xế nhân viên và Điều phối viên do Admin/Điều phối cấp và quản lý tại Backend.
- **Điều phối tập trung (`/Admin/Dispatch`):** Điều phối viên gán xe công ty và tài xế cho từng đơn hàng. Backend kiểm tra chặt chẽ: tải trọng, kiểu thùng, kích thước/container, trạng thái `Ready` (chặn xe `Maintenance`), hạn đăng kiểm & hạn GPLX, hạng bằng lái phù hợp (`FC` cho đầu kéo/container, `C` trở lên cho xe ≥ 3.5 tấn, `B2` cho xe < 3.5 tấn), không trùng lịch chạy và chống gán trùng đồng thời bằng Transaction + `RowVersion` + Filtered Unique Index `UX_Bookings_Shipment_Active`.
- **Bảo mật & Phân quyền:** Kiểm tra RBAC & quyền sở hữu dữ liệu tại Backend trên mọi Controller; thông tin liên hệ tài xế chỉ hiển thị cho Khách hàng sau khi đơn được điều xe thành công (`Assigned` trở đi).
- **Vòng đời vận chuyển 9 trạng thái & Tài chính khép kín:** Theo dõi từ `Open` → `Assigned` → `GoingToPickup` → `PickedUp` → `InTransit` → `Delivered` → `Completed`, ghi nhận chi phí chuyến, duyệt hóa đơn cầu đường (BOT) vào **Ví tài xế** (phí cầu đường do công ty chịu), đánh giá **SLA thưởng giao trước hạn / phạt quá hạn** (có miễn trừ theo lý do riêng), tự động phát hành hóa đơn công nợ, tính lương/phụ cấp/thưởng/phạt hàng tháng cho 50+ tài xế và in **Phiếu Vận Đơn / Lệnh Điều Xe (A4)**.

---

## 3. Tiến độ Phát triển Theo Giai đoạn (Hoàn thành 11 Giai đoạn + Nâng cấp Model A TMS)

| Giai đoạn | Nội dung | Trạng thái |
| :---: | :--- | :--- |
| **1–3** | Phân tích hệ thống (SRS/ERD/UML), khởi tạo ASP.NET Core MVC, CSDL SQL Server & Migration | **Hoàn thành** |
| **4–6** | Identity & RBAC, Quản lý Tài xế/Phương tiện tách độc lập, Chủ hàng đăng đơn 63 tỉnh | **Hoàn thành** |
| **7–9** | Backend Matching, Booking chống đồng thời (`RowVersion`), Vòng đời 9 trạng thái, Đánh giá & Khiếu nại | **Hoàn thành** |
| **10–11** | Quản trị Admin, SignalR thời gian thực, Bản đồ Leaflet/OSRM, Giao diện Command Center & Master-Detail | **Hoàn thành** |
| **Model A** | **Chuyển đổi sang Công ty Vận tải (50+ tài xế, 50+ xe, Điều phối, Bảo trì, Tài chính, Bảng lương & Vận đơn A4)** | **Hoàn thành** |

---

## 4. Tóm tắt Những gì Đã Thực hiện

1. **Giai đoạn 1–3 – Phân tích, Kiến trúc & CSDL:** Tài liệu phân tích/triển khai trong `Documentation/01..08`, cố định `.NET 8.0 LTS`, EF Core Fluent API (`DeleteBehavior.Restrict`, `RowVersion`, Filtered Unique Index) và bộ danh mục xe/thùng/tải trọng độc lập.
2. **Giai đoạn 4–6 – Xác thực, Hồ sơ & Đăng đơn:** ASP.NET Core Identity (mật khẩu mạnh, Lockout, Cookie `HttpOnly`, CSRF), lưu trữ giấy tờ ngoài `wwwroot` qua `IFileStorageService`, Shipper Dashboard và quản lý đơn hàng đầy đủ.
3. **Giai đoạn 7–9 – Matching, Giao dịch Đồng thời & Vận hành:** `IVehicleMatchingService`, kiểm soát đồng thời 1 Booking/chuyến, `IShipmentLifecycleService` (9 trạng thái + ảnh minh chứng), đánh giá 1–5 sao & xử lý khiếu nại.
4. **Giai đoạn 10–11 – SignalR, Bản đồ OSRM & Giao diện Nâng cao:** `TruckLinkHub` realtime Toast UI; `MapController` proxy ArcGIS Geocoding/Nominatim + OSRM vẽ lộ trình đường bộ & tính km thực tế; giao diện Admin Command Center (Chart.js, bản đồ đội xe, Dark Mode) và Master-Detail Portal cho Driver/Shipper.
5. **Chuyển đổi sang Mô hình Công ty Vận tải (Model A TMS – 4 Bước Trọn Bộ):**
   - **Bước 1 – Đội xe Công ty, Role `Dispatcher` & Seeder 50 Tài xế / 50 Xe:** Tách `Vehicle.DriverId` thành nullable (hỗ trợ xe dự phòng), bổ sung role `Dispatcher` (`AppRoles.AdminOrDispatcher`), Admin/Điều phối thêm mới nhân viên (`TX-001`..`TX-050`) và CRUD 50+ xe tải/container qua `FleetDemoSeeder`, khóa đăng ký tự do `Driver`/`Admin`/`Dispatcher` ở cổng công khai.
   - **Bước 2 – Điều phối Tập trung, Lịch 7 ngày & Báo giá Tự động:** `PricingService` + `/Map/EstimatePrice` gợi ý giá cước tự động theo km OSRM và bảng giá `PricingRules`; Trung tâm Điều phối `/Admin/Dispatch` & Lịch đội xe `/Admin/Dispatch/Schedule` kiểm tra tải trọng, kiểu thùng, hạng GPLX `B2`/`C`/`FC`, hạn đăng kiểm và chống trùng lịch; cổng Driver chuyển sang nhận Lệnh điều xe + xác nhận nhận lệnh (`/Driver/Trips`).
   - **Bước 3 – Bảo trì Phương tiện & Cảnh báo Hết hạn Giấy tờ (`/Admin/Maintenance`):** Cảnh báo xe sắp hết đăng kiểm và tài xế sắp hết GPLX trong 30 ngày; đưa xe vào bảo dưỡng tự động khóa điều xe (`Maintenance`) và mở lại (`Ready`) khi hoàn tất; tài xế gửi báo hỏng từ `/Driver/Vehicles`.
   - **Bước 4 – Tài chính, Hóa đơn, Bảng lương 50 Tài xế & Phiếu Vận Đơn A4 (`/Admin/Finance`):** Theo dõi Doanh thu / Chi phí chuyến (`TripExpenses`) / Bảo trì / Lợi nhuận gộp từng chuyến; tự động phát hành Hóa đơn (`Invoices`) khi `Completed` + ghi nhận thu tiền (`Unpaid` → `PartiallyPaid` → `Paid`); tổng hợp Bảng lương hàng tháng cho toàn bộ tài xế (`DriverSettlements`); chỉnh sửa Bảng giá cước; Công nợ Khách hàng (`/Shipper/Invoices`) và trang in **Phiếu Vận Đơn / Lệnh Điều Xe A4** (`Waybill.cshtml`).
   - **Bước 5 – Phụ phí Cầu đường vào Ví Tài xế & Thưởng/Phạt SLA Giao hàng (`/Admin/Finance/TollApprovals`, `/Admin/Finance/SlaReviews`, `/Driver/Wallet`):**
     - **Phụ phí cầu đường (BOT):** Công ty chịu hoàn toàn (khách chỉ thanh toán cước giao hàng). Tài xế nộp ảnh hóa đơn cầu đường → Điều phối viên kiểm tra ảnh biên lai & duyệt → tự động cộng tiền vào **`Driver.WalletBalance`** + ghi sổ cái **`DriverWalletTransactions`** + hỗ trợ tất toán ví.
     - **Thưởng giao trước hạn:** Giao sớm từ 1 giờ trở lên cộng **1%/giờ** (`EarlyBonusPercentPerHour`, cấu hình trên `PricingRules`) **vừa thưởng lương tài xế (`Bonus`) vừa giảm trừ trực tiếp trên hóa đơn khách**.
     - **Phạt giao quá hạn & Miễn trừ phạt:** Quá hạn **≤ 3 giờ** tự động vào diện **Xem xét** (`LateUnderReview`, chưa phạt); quá hạn **> 3 giờ** tự động áp phạt **30.000 VNĐ/giờ** trừ lương tài xế (`Deduction`). Điều phối viên/Admin hỗ trợ **Miễn trừ phạt** với nhóm lý do riêng (*Hỏng xe, Kẹt xe, Bão lũ/Thiên tai, Kho khách chậm, Kiểm tra hành chính...*) kèm `AdminAuditLog`.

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
│   │   ├── Driver/                             # Dashboard, Wallet (ví hoàn ứng BOT), Profile, Vehicles (báo hỏng), Trips (lệnh điều xe, chi phí, in A4)
│   │   ├── Shipper/                            # Dashboard, Profile, Shipments (báo giá tự động, OSRM), Invoices, Reviews, Complaints
│   │   └── Admin/                              # Dashboard, Dispatch & Schedule, Drivers, Vehicles, Maintenance, Finance (P&L, Invoices, TollApprovals, SlaReviews, Settlements, Pricing), Shipments, Shippers, Complaints, VehicleCatalog, AuditLogs
│   ├── Constants/                              # AppRoles (Admin, Dispatcher, Driver, Shipper), VietnamProvinces, CargoTypes
│   ├── Controllers/                            # HomeController, AccountController, FilesController, NotificationsController, MapController
│   ├── Data/                                   # ApplicationDbContext, Configurations, Migrations, SeedData, AdminBootstrapper, FleetDemoSeeder
│   ├── Helpers/                                # ShipmentStatusHelper, MapHelper, DeliverySlaHelper
│   ├── Hubs/                                   # TruckLinkHub (SignalR)
│   ├── Models/                                 # 22 Entities & 20 Enums (DriverWalletTransaction, PricingRule, VehicleMaintenance, TripExpense, Invoice, DriverSettlement...)
│   ├── Services/                               # PricingService, DispatchService, DriverWalletService, VehicleMatching, Booking, ShipmentLifecycle, Notification, AuditLog, FileStorage
│   ├── ViewComponents/                         # AdminSidebarViewComponent, PortalSidebarViewComponent
│   ├── ViewModels/
│   ├── Views/                                  # Home, Account, Notifications, Shared (Waybill.cshtml A4, _PortalLayout, _ShipmentMapCard)
│   ├── wwwroot/                                # css (site.css, admin-dashboard.css, portal-dashboard.css), js, lib
│   └── Program.cs
└── TruckLink.Tests/                            # 26 bài kiểm thử tích hợp E2E (Phase 4–11 + ModelATmsTests + TollWalletAndSlaTests)
```

---

## 6. Hướng dẫn Cài đặt, Chạy, Kiểm thử & Publish

```powershell
# 1. Cấu hình chuỗi kết nối & tài khoản Admin bảo mật (User Secrets)
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=TruckLinkDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;" --project TruckLink/TruckLink.csproj
dotnet user-secrets set "AdminSeed:Email" "admin@trucklink.vn" --project TruckLink/TruckLink.csproj
dotnet user-secrets set "AdminSeed:Password" "TruckLink@2026!Admin" --project TruckLink/TruckLink.csproj
dotnet user-secrets set "AdminSeed:FullName" "Quản trị viên TruckLink" --project TruckLink/TruckLink.csproj

# 2. Tạo/cập nhật cơ sở dữ liệu SQL Server (đã bao gồm Migration ConvertToCompanyFleetTms)
dotnet ef database update --project TruckLink/TruckLink.csproj

# 3. Chạy toàn bộ 26 bài kiểm thử tự động (sử dụng DB riêng TruckLinkDb_Test)
dotnet test TruckLink.sln

# 4. Chạy website cục bộ (tự động seed 50 tài xế + 50 xe nếu bật FleetDemoSeed:Enabled trong appsettings.Development.json)
dotnet run --project TruckLink/TruckLink.csproj --urls http://localhost:5080

# 5. Đóng gói Publish Production
dotnet publish TruckLink/TruckLink.csproj -c Release -o ./publish
```

### Tài khoản Demo (Môi trường phát triển cục bộ)

- **Đường dẫn đăng nhập chung:** `http://localhost:5080/Account/Login` *(hệ thống tự điều hướng về đúng phân hệ theo vai trò sau khi đăng nhập)*

| Vai trò | Email | Mật khẩu | Ghi chú |
| :--- | :--- | :--- | :--- |
| **Quản trị viên (Admin)** | `admin@trucklink.vn` | `TruckLink@2026!Admin` | Khởi tạo tự động qua `AdminBootstrapper` từ User Secrets |
| **Điều phối viên (Dispatcher)** | `dispatcher@trucklink.vn` | `Dispatch@2026!` | Truy cập `/Admin/Dispatch`, `/Admin/Dispatch/Schedule`, `/Admin/Maintenance`, `/Admin/Finance` |
| **Khách hàng (Shipper)** | `khachhang@trucklink.vn` | `Shipper@2026!` | Khách hàng doanh nghiệp mẫu (hoặc tự đăng ký mới tại `/Account/Register`) |
| **50 Tài xế nhân viên (Driver)** | `tx001@trucklink.vn` .. `tx050@trucklink.vn` | `Driver@2026!` | 50 tài xế nhân viên (`TX-001`..`TX-050`) hạng `B2`/`C`/`FC`; ví dụ dùng `tx001@trucklink.vn` để test lệnh điều xe & chi phí |

> **Lưu ý bảo mật:** Mật khẩu trong bảng trên chỉ phục vụ kiểm thử môi trường Development cục bộ (`FleetDemoSeed:Enabled = true`). Khi triển khai Production, tắt `FleetDemoSeed:Enabled` và cấu hình tài khoản Admin qua `AdminSeed` trong User Secrets hoặc biến môi trường.
