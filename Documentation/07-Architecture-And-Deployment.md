# Tài liệu Kiến trúc & Hướng dẫn Triển khai – TruckLink

> **Phiên bản:** 1.0 (Hoàn thiện Giai đoạn 11)  
> **Nền tảng:** .NET 8.0 LTS • ASP.NET Core MVC • Entity Framework Core 8 • SQL Server • ASP.NET Core Identity • SignalR

---

## 1. Kiến trúc Hệ thống Thực tế

```mermaid
flowchart TD
    Client["Trình duyệt Client (Desktop / Tablet / Mobile)"]
    MVC["ASP.NET Core MVC (Home, Account, Files, Notifications + Areas: Driver, Shipper, Admin)"]
    HUB["SignalR Hub (/hubs/trucklink - Authorize)"]
    SVC["Tầng Dịch vụ Nghiệp vụ (VehicleMatching, Booking FCFS, ShipmentLifecycle, Notification, AuditLog, FileStorage)"]
    DATA["ApplicationDbContext (EF Core 8 + IdentityDbContext + Configurations)"]
    SQL[("SQL Server (TruckLinkDb)")]
    STORAGE[("Lưu trữ Tệp (wwwroot/uploads công khai & App_Data/private-docs bảo mật)")]

    Client -->|"HTTPS Razor / Forms + CSRF"| MVC
    Client -->|"WebSocket / Long Polling"| HUB
    MVC --> SVC
    SVC --> HUB
    SVC --> DATA
    SVC --> STORAGE
    DATA --> SQL
```

### Tầng Dịch vụ Đã Triển khai (`TruckLink/Services/`)
| Giao diện | Lớp triển khai | Trách nhiệm chính |
| :--- | :--- | :--- |
| `IFileStorageService` | `LocalFileStorageService` | Kiểm tra dung lượng ≤ 5 MB, phần mở rộng, chữ ký magic bytes; tách lưu công khai và lưu bảo mật ngoài `wwwroot`. |
| `IVehicleMatchingService` | `VehicleMatchingService` | Đối chiếu loại xe, kiểu thùng, tải trọng, container 20ft/40ft/45ft, kích thước/thể tích; dịch lọc thành SQL `EXISTS`. |
| `IBookingService` | `BookingService` | Nhận chuyến FCFS trong Transaction với `RowVersion` và `UX_Bookings_Shipment_Active`; xử lý 7 tình huống lỗi. |
| `IShipmentLifecycleService` | `ShipmentLifecycleService` | Thực thi ma trận 9 trạng thái, ghi `ShipmentStatusHistories`, xử lý nghiệm thu và báo cáo tranh chấp `Disputed`. |
| `INotificationService` | `NotificationService` | Lưu bảng `Notifications` và đẩy realtime qua `IHubContext<TruckLinkHub>` tới `Clients.User(userId)`. |
| `IAuditLogService` | `AuditLogService` | Ghi vết mọi thao tác quản trị vào `AdminAuditLogs`. |

---

## 2. Bảo mật & Tối ưu Hiệu năng

- **Bảo mật Xác thực & Phân quyền:**
  - Mật khẩu tối thiểu 8 ký tự (chữ hoa, chữ thường, số), hash bởi ASP.NET Core Identity; Lockout 5 lần sai khóa 15 phút.
  - Cookie `HttpOnly = true`, `SameSite = Lax`, `SecurePolicy = SameAsRequest`, Sliding Expiration 7 ngày.
  - `[ValidateAntiForgeryToken]` trên mọi form `POST`; `[Authorize(Roles = ...)]` và kiểm tra quyền sở hữu tài nguyên (`DriverId`, `ShipperId`, `UserId`) ở tầng Controller/Service.
  - Giấy tờ nhạy cảm (CCCD, GPLX, đăng ký, đăng kiểm) lưu ở `App_Data/private-docs` và tải qua `FilesController` có kiểm tra quyền.
  - Không để lộ chuỗi kết nối database hoặc mật khẩu Admin trong mã nguồn/Git.
- **Tối ưu Hiệu năng:**
  - Toàn bộ truy vấn DB sử dụng `async`/`await` và `.AsNoTracking()` cho màn hình chỉ đọc.
  - Phân trang phía máy chủ (`Skip`/`Take`) trên Marketplace, Shipments, Notifications và các danh sách Admin.
  - Index ghép trên `Shipments(Status, PickupProvince, DeliveryProvince, PickupTime)` và `Notifications(UserId, IsRead, CreatedAt)`.

---

## 3. Hướng dẫn Cài đặt & Chạy Phát triển

### Yêu cầu môi trường
- .NET SDK `8.0.425` (được cố định qua `global.json`).
- Microsoft SQL Server (SQL Server Express `.\SQLEXPRESS` hoặc SQL Server Standard/Enterprise).
- EF Core CLI (`dotnet ef`, nếu chưa cài: `dotnet tool install --global dotnet-ef`).

### Các bước thiết lập lần đầu
```powershell
# 1. Thiết lập chuỗi kết nối an toàn bằng User Secrets
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=TruckLinkDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;" --project TruckLink/TruckLink.csproj

# 2. Thiết lập tài khoản Admin khởi tạo ban đầu (không lưu trong mã nguồn)
dotnet user-secrets set "AdminSeed:Email" "admin@trucklink.vn" --project TruckLink/TruckLink.csproj
dotnet user-secrets set "AdminSeed:Password" "<Mat_Khau_Manh_Cua_Ban>" --project TruckLink/TruckLink.csproj

# 3. Tạo database và áp dụng Migration
dotnet ef database update --project TruckLink/TruckLink.csproj

# 4. Chạy ứng dụng
dotnet run --project TruckLink/TruckLink.csproj --urls http://localhost:5080
```

---

## 4. Cấu hình Production, Publish & Triển khai Máy chủ

### 4.1. Cấu hình Biến môi trường Production (Windows / IIS / Linux)
Thay vì `user-secrets`, trên máy chủ Production cấu hình biến môi trường (Environment Variables):
- `ASPNETCORE_ENVIRONMENT=Production`
- `ConnectionStrings__DefaultConnection="Server=<SQL_HOST>;Database=TruckLinkDb;User Id=<DB_USER>;Password=<DB_PASS>;Encrypt=True;TrustServerCertificate=False;MultipleActiveResultSets=true;"`
- `AdminSeed__Email="<admin_email>"`
- `AdminSeed__Password="<strong_admin_password>"` *(có thể xóa biến môi trường này sau lần khởi động tạo Admin đầu tiên)*

### 4.2. Lệnh Publish ASP.NET Core
```powershell
dotnet publish TruckLink/TruckLink.csproj -c Release -o ./publish
```

### 4.3. Triển khai lên IIS (Windows Server)
1. Cài đặt **.NET 8.0 Hosting Bundle** trên Windows Server.
2. Tạo Site mới trên IIS Manager trỏ thư mục vật lý tới `./publish`.
3. Cấu hình Application Pool dùng **.NET CLR Version: No Managed Code**.
4. Cấp quyền `Modify` cho tài khoản AppPool (`IIS AppPool\<AppPoolName>`) vào thư mục `wwwroot\uploads` và `App_Data\private-docs`.
5. Gắn chứng chỉ SSL/HTTPS (port `443`) và bật **WebSocket Protocol** trong Windows Features (`IIS-WebSockets`) để SignalR hoạt động tối ưu qua WebSocket.
6. Chạy `dotnet ef database update` (hoặc tạo SQL script bằng `dotnet ef migrations script --idempotent -o migrate.sql`) trước khi mở traffic người dùng.
