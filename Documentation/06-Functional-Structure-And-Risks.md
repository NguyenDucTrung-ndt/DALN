# Cấu trúc Chức năng & Các Vấn đề Cần Giải quyết Trước khi Lập trình – TruckLink

> **Phiên bản:** 1.0  
> **Mục tiêu:** Hệ thống hóa cây chức năng phân theo `Areas` / `Controllers` của ASP.NET Core MVC và liệt kê các rủi ro kỹ thuật – nghiệp vụ cần chốt trước khi bước vào Giai đoạn 2.

---

## 1. Cấu trúc Chức năng Toàn Hệ thống

### 1.1. Sơ đồ Phân rã Chức năng (Functional Tree)

```mermaid
flowchart TD
    ROOT["Hệ thống TruckLink (ASP.NET Core MVC)"]

    PUB["Công khai & Xác thực"]
    DRV["Areas/Driver (Tài xế)"]
    SHP["Areas/Shipper (Chủ hàng)"]
    ADM["Areas/Admin (Quản trị)"]
    SHR["Dùng chung & Thời gian thực"]

    ROOT --> PUB
    ROOT --> DRV
    ROOT --> SHP
    ROOT --> ADM
    ROOT --> SHR

    PUB --> P1["Trang chủ / Giới thiệu / Liên hệ"]
    PUB --> P2["Đăng ký Driver & Shipper"]
    PUB --> P3["Đăng nhập / Đăng xuất / Điều hướng Role"]

    DRV --> D1["Dashboard Tài xế"]
    DRV --> D2["Hồ sơ & Giấy tờ xác minh"]
    DRV --> D3["Quản lý Đa phương tiện"]
    DRV --> D4["Marketplace Tìm & Lọc chuyến"]
    DRV --> D5["Nhận chuyến FCFS & Vận chuyển"]

    SHP --> S1["Dashboard Chủ hàng"]
    SHP --> S2["Hồ sơ Cá nhân / Doanh nghiệp"]
    SHP --> S3["Đăng chuyến (3 nhóm trường)"]
    SHP --> S4["Quản lý / Sửa / Hủy chuyến"]
    SHP --> S5["Xem Tài xế, Xác nhận Hoàn thành & Đánh giá"]

    ADM --> A1["Dashboard & Biểu đồ"]
    ADM --> A2["Kiểm duyệt Tài xế & Chủ hàng"]
    ADM --> A3["Kiểm duyệt Xe & Danh mục Xe"]
    ADM --> A4["Giám sát Chuyến & Xử lý Khiếu nại"]
    ADM --> A5["Nhật ký Kiểm toán (Audit Log)"]

    SHR --> R1["Thông báo & SignalR TruckLinkHub"]
    SHR --> R2["FilesController (Tài liệu bảo mật)"]
```

### 1.2. Bản đồ Area / Controller / Chức năng dự kiến

| Phân khu | Controller | Các Action / Chức năng chính | Phân quyền Backend |
| :--- | :--- | :--- | :--- |
| **Root (Public)** | `HomeController` | `Index` (Trang chủ), `About` (Giới thiệu), `Contact` (Liên hệ), `Error` | `[AllowAnonymous]` |
| **Root (Auth)** | `AccountController` | `Register`, `RegisterDriver`, `RegisterShipper`, `Login`, `Logout` (POST), `AccessDenied` | `[AllowAnonymous]` (trừ `Logout` `[Authorize]`) |
| **Root (Shared)** | `NotificationsController` | `Index`, `GetUnreadCount`, `MarkAsRead`, `MarkAllAsRead` | `[Authorize]` |
| **Root (Shared)** | `FilesController` | `ViewDocument(id)` (kiểm tra quyền chủ sở hữu hoặc `Admin` trước khi trả stream file) | `[Authorize]` |
| **Root (Real-time)** | `TruckLinkHub` | Đẩy thông báo cá nhân theo `UserId` & thông báo chuyến mới theo điều kiện xe | `[Authorize]` |
| **`Areas/Driver`** | `DashboardController` | `Index` (KPI chuyến đang chạy, hoàn thành, chuyến mới gợi ý, thông báo) | `[Authorize(Roles = "Driver")]` |
| **`Areas/Driver`** | `ProfileController` | `Index`, `Edit`, `UploadDocument` (CCCD, GPLX, ảnh đại diện) | `[Authorize(Roles = "Driver")]` |
| **`Areas/Driver`** | `VehiclesController` | `Index`, `Details`, `Create`, `Edit`, `Delete` (Soft delete + Ownership check) | `[Authorize(Roles = "Driver")]` |
| **`Areas/Driver`** | `MarketplaceController` | `Index` (lọc đa tiêu chí + lọc theo xe + phân trang), `Details` | `[Authorize(Roles = "Driver")]` |
| **`Areas/Driver`** | `TripsController` | `Accept` (FCFS POST), `Active`, `History`, `Details`, `UpdateStatus` (kèm upload ảnh), `ReportIssue` | `[Authorize(Roles = "Driver")]` |
| **`Areas/Shipper`** | `DashboardController` | `Index` (KPI tổng chuyến, đang tìm xe, đã nhận, đang vận chuyển, hoàn thành, hủy) | `[Authorize(Roles = "Shipper")]` |
| **`Areas/Shipper`** | `ProfileController` | `Index`, `Edit` (thông tin cá nhân/doanh nghiệp, MST, địa chỉ, SĐT) | `[Authorize(Roles = "Shipper")]` |
| **`Areas/Shipper`** | `ShipmentsController` | `Index` (lọc ngày & trạng thái), `Create`, `Edit` (chỉ `Open`), `Cancel`, `Details` (hiển thị thông tin tài xế khi `>= Assigned`), `ConfirmCompleted` | `[Authorize(Roles = "Shipper")]` |
| **`Areas/Shipper`** | `ReviewsController` | `Create` (đánh giá tài xế sau khi `Completed`) | `[Authorize(Roles = "Shipper")]` |
| **`Areas/Shipper`** | `ComplaintsController` | `Index`, `Create`, `Details` (khiếu nại chuyến hàng) | `[Authorize(Roles = "Shipper")]` |
| **`Areas/Admin`** | `DashboardController` | `Index`, `GetChartData` (8 chỉ số KPI + biểu đồ theo thời gian) | `[Authorize(Roles = "Admin")]` |
| **`Areas/Admin`** | `DriversController` | `Index`, `Details`, `Approve`, `Reject`, `ToggleLock` | `[Authorize(Roles = "Admin")]` |
| **`Areas/Admin`** | `ShippersController` | `Index`, `Details`, `Verify`, `ToggleLock` | `[Authorize(Roles = "Admin")]` |
| **`Areas/Admin`** | `VehiclesController` | `Index`, `Details`, `Approve`, `Reject`, `Lock` | `[Authorize(Roles = "Admin")]` |
| **`Areas/Admin`** | `VehicleCatalogController` | Quản lý `VehicleTypes`, `VehicleBodyTypes`, `LoadCapacities` (CRUD + bật/tắt) | `[Authorize(Roles = "Admin")]` |
| **`Areas/Admin`** | `ShipmentsController` | `Index`, `Details`, `ForceCancel` | `[Authorize(Roles = "Admin")]` |
| **`Areas/Admin`** | `ComplaintsController` | `Index`, `Details`, `Resolve` | `[Authorize(Roles = "Admin")]` |
| **`Areas/Admin`** | `AuditLogsController` | `Index` (xem lịch sử thao tác quản trị) | `[Authorize(Roles = "Admin")]` |

---

## 2. Mười Vấn đề Trọng yếu Cần Giải quyết Trước khi Lập trình

| STT | Vấn đề | Rủi ro nếu bỏ qua | Phương án giải quyết đề xuất |
| :---: | :--- | :--- | :--- |
| **1** | **Cố định phiên bản .NET 8.0 LTS (`global.json`)** | Máy cài đồng thời `.NET SDK 11.0.100` (mặc định) và `8.0.425`. Nếu chạy `dotnet new` trực tiếp, project sẽ tạo theo .NET 11 (không phải LTS). | Tạo file `global.json` chỉ định SDK `8.0.425` (với `rollForward: latestFeature`) ngay đầu Giai đoạn 2 trước khi tạo `.csproj`. |
| **2** | **Bảo mật Connection String SQL Server (`.\SQLEXPRESS`)** | Đưa chuỗi kết nối hoặc tài khoản DB lên Git làm lộ thông tin kết nối (vi phạm yêu cầu chất lượng code). | Không đặt chuỗi kết nối thật trong `appsettings.json`; lưu trong `dotnet user-secrets` cho môi trường Development và biến môi trường cho Production. |
| **3** | **Lỗi Multiple Cascade Paths trên SQL Server** | EF Core sinh Migration có nhiều đường `ON DELETE CASCADE` cùng trỏ về `AspNetUsers`, SQL Server sẽ báo lỗi ngay khi chạy `Update-Database`. | Cấu hình `DeleteBehavior.Restrict` cho các quan hệ đa đường dẫn trong `OnModelCreating`; dùng xóa mềm (`IsDeleted`, `IsActive`) cho hồ sơ và phương tiện. |
| **4** | **Xử lý đồng thời FCFS khi nhận chuyến** | Hai tài xế nhấn "Nhận chuyến" cùng mili-giây có thể tạo 2 `Booking` hoặc ghi đè `AssignedDriverId` nếu chỉ check `if (Status == Open)` thông thường. | Kết hợp 3 lớp: (1) Transaction trong `BookingService`, (2) `[Timestamp] byte[] RowVersion` trên `Shipments`, (3) Filtered Unique Index `UX_Bookings_Shipment_Active` ở SQL Server. |
| **5** | **Đồng bộ logic Matching phương tiện ở Backend** | Nếu chỉ ẩn nút trên UI hoặc lọc thiếu điều kiện (quên kiểm tra kích thước thùng hoặc Container 20ft/40ft), tài xế có thể gửi POST nhận sai loại xe. | Xây dựng `IVehicleMatchingService` dùng chung cho cả truy vấn lọc Marketplace (`IQueryable`) lẫn kiểm tra điều kiện cứng khi nhấn Nhận chuyến. |
| **6** | **Bảo mật tệp giấy tờ nhạy cảm (`DriverDocuments`)** | Lưu CCCD, GPLX, giấy đăng ký/đăng kiểm vào `wwwroot/uploads` khiến bất kỳ ai đoán được URL đều tải xem được công khai. | Lưu ảnh công khai (ảnh hàng hóa, avatar, ảnh xe đã duyệt) ở `wwwroot/uploads`; lưu giấy tờ định danh/pháp lý trong `App_Data/private-docs` và chỉ trả file qua `FilesController` sau khi xác minh quyền sở hữu hoặc Role `Admin`. |
| **7** | **Chuẩn hóa danh mục Tỉnh/Thành phố Việt Nam** | Cho chủ hàng gõ tự do tên tỉnh (VD: `"TP HCM"`, `"Hồ Chí Minh"`, `"Sài Gòn"`) làm bộ lọc Marketplace không khớp kết quả. | Tạo danh mục chuẩn Tỉnh/Thành phố (dùng chung dropdown cho form Đăng chuyến và bộ lọc Marketplace). |
| **8** | **Khởi tạo tài khoản Admin an toàn** | Đặt mật khẩu Admin cố định như `Admin@123` trong code hoặc Migration gây rủi ro bảo mật nghiêm trọng. | Đọc email/mật khẩu khởi tạo Admin từ User Secrets / Environment Variables trong seeder chỉ chạy khi chưa có tài khoản thuộc Role `Admin` (hoặc tạo qua công cụ CLI nội bộ). |
| **9** | **Giải phóng tài nguyên khi hủy chuyến hoặc tranh chấp** | Hủy chuyến ở trạng thái `Assigned` nhưng quên cập nhật `Bookings.Status = Cancelled` sẽ khiến Filtered Unique Index chặn nhận lại hoặc làm sai lệch số liệu Dashboard. | Mọi logic hủy/chốt tranh chấp đều đi qua `IShipmentLifecycleService` để cập nhật đồng bộ `Shipments`, `Bookings` và `ShipmentStatusHistories` trong cùng Transaction. |
| **10** | **Kiểm soát dữ liệu đẩy qua SignalR** | Phát broadcast sự kiện `TripAccepted` toàn hệ thống có thể làm lộ tên/SĐT tài xế hoặc giá cước cho các tài khoản không liên quan. | Chỉ gửi thông báo nhận chuyến qua `Clients.User(shipperUserId)`; sự kiện chuyến mới chỉ gửi thông tin tóm tắt công khai trên Marketplace tới nhóm Driver đủ điều kiện. |
