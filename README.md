# TruckLink – Hệ thống Kết nối Chủ hàng và Tài xế Xe tải

Ứng dụng web ASP.NET Core MVC kết nối **Chủ hàng (Shipper)** có nhu cầu vận chuyển hàng hóa với **Tài xế xe tải (Driver)** đã được xác minh, dưới sự kiểm duyệt và điều hành của **Quản trị viên (Admin)**.

---

## 1. Công nghệ & Môi trường (Đã chốt)

- **Nền tảng:** .NET 8.0 LTS (SDK `8.0.425`), ASP.NET Core MVC, Razor Views.
- **Giao diện:** HTML5, CSS3, JavaScript, Bootstrap 5 (Responsive Desktop / Tablet / Mobile).
- **Cơ sở dữ liệu:** Microsoft SQL Server Express (`.\SQLEXPRESS`), Entity Framework Core 8 (Migrations).
- **Xác thực & Thời gian thực:** ASP.NET Core Identity (3 Roles: `Driver`, `Shipper`, `Admin`), SignalR.

---

## 2. Quy tắc Nghiệp vụ Cốt lõi

- Tài xế và phương tiện phải được Admin xác minh (`Verified`) trước khi nhận chuyến.
- Một tài xế có thể sở hữu nhiều phương tiện; **Loại xe**, **Tải trọng**, **Kiểu thùng** và **Container (20ft/40ft)** được quản lý độc lập.
- Một chuyến hàng chỉ có tối đa một tài xế nhận chính theo cơ chế **First-Come, First-Served (FCFS)**, chống nhận trùng đồng thời ở tầng Transaction + `RowVersion` + Unique Index.
- Đối chiếu tương thích phương tiện (Matching) và kiểm tra phân quyền/quyền sở hữu (RBAC + Ownership Check) bắt buộc thực hiện tại Backend.
- Thông tin liên hệ chi tiết của tài xế chỉ hiển thị cho chủ hàng sở hữu chuyến sau khi chuyến được nhận thành công (`Assigned` trở đi).
- Theo dõi đầy đủ vòng đời 9 trạng thái chuyến hàng kèm lịch sử thay đổi và ảnh minh chứng.

---

## 3. Tiến độ Phát triển Theo Giai đoạn

| Giai đoạn | Nội dung | Trạng thái |
| :---: | :--- | :--- |
| **1** | Phân tích nghiệp vụ, Use Case, Activity, ERD/CSDL, SRS & Cấu trúc chức năng | **Hoàn thành** |
| **2** | Khởi tạo ASP.NET Core MVC, cấu trúc thư mục, Layout & giao diện nền tảng | **Hoàn thành** |
| **3** | Thiết kế Entity, `ApplicationDbContext`, kết nối SQL Server, Migration & Seed danh mục | **Hoàn thành** |
| **4** | Đăng ký, Đăng nhập, Đăng xuất & Phân quyền Identity (3 Roles) | **Hoàn thành** |
| **5** | Phân hệ Driver: Dashboard, Hồ sơ, Giấy tờ & Quản lý đa phương tiện | **Hoàn thành** |
| **6** | Phân hệ Shipper: Dashboard, Hồ sơ, Đăng chuyến & Quản lý chuyến | **Hoàn thành** |
| **7** | Marketplace Tìm kiếm, Lọc đa tiêu chí & Matching xe cho Tài xế | **Hoàn thành** |
| **8** | Nghiệp vụ Nhận chuyến FCFS, chống đồng thời & hiển thị thông tin tài xế | **Hoàn thành** |
| **9** | Quản lý quá trình vận chuyển (9 trạng thái, ảnh bàn giao, lịch sử) | **Hoàn thành** |
| **10** | Trang Quản trị Admin (Thống kê, Kiểm duyệt, Danh mục xe, Khiếu nại, Audit Log) | **Hoàn thành** |
| **11** | SignalR thời gian thực, Hoàn thiện UI/UX, Kiểm thử, Bảo mật, Tối ưu & Triển khai | Chưa triển khai |

---

## 4. Nhật ký Những gì Đã Thực hiện

### Giai đoạn 1 – Phân tích và Thiết kế Hệ thống (Hoàn thành)

1. **Khảo sát môi trường:** Kiểm tra `.NET SDK` (`8.0.425` LTS & `11.0.100`), `SQL Server Express` (`.\SQLEXPRESS` đang chạy), `LocalDB` và `Git`, chốt stack `.NET 8.0 LTS` + `.\SQLEXPRESS`.
2. **Phân tích nghiệp vụ & Kiến trúc tổng quan** ([01-Project-Overview.md](Documentation/01-Project-Overview.md)):
   - Phân tích chi tiết mục tiêu, đặc thù sử dụng và toàn bộ chức năng của 3 nhóm người dùng (`Driver`, `Shipper`, `Admin`) cùng `Guest`.
   - Thiết kế kiến trúc phân tầng MVC (`Areas/Driver`, `Areas/Shipper`, `Areas/Admin`, `Services`, `Data`, `Hubs`) và định hướng UI/UX logistics (Navy – Trắng – Xanh dương, Mobile-first cho tài xế).
3. **Đặc tả yêu cầu phần mềm – SRS** ([02-SRS.md](Documentation/02-SRS.md)):
   - Hệ thống hóa đầy đủ Functional Requirements (`FR-PUB`, `FR-AUTH`, `FR-DRV`, `FR-SHP`, `FR-MKT`, `FR-BKG`, `FR-TRK`, `FR-ADM`, `FR-RTN`, `FR-REV`, `FR-CMP`).
   - Xác định Non-Functional Requirements (Bảo mật, Hiệu năng, Đồng thời, Khả dụng, Bảo trì) và 16 Business Rules (`BR-01`..`BR-16`), bao gồm ma trận chuyển trạng thái hợp lệ cho 9 trạng thái chuyến hàng.
4. **Thiết kế Use Case** ([03-UseCase-Diagrams.md](Documentation/03-UseCase-Diagrams.md)):
   - Xây dựng sơ đồ kế thừa Actor (`Generalization`), sơ đồ Use Case tổng quan và 6 sơ đồ chi tiết theo phân hệ thể hiện rõ quan hệ `Association`, `<<include>>`, `<<extend>>`.
   - Đặc tả chi tiết 8 Use Case trọng yếu (Đăng ký, Đăng ký xe, Đăng chuyến, Lọc Marketplace, Nhận chuyến FCFS, Xem thông tin tài xế, Cập nhật vận chuyển, Admin kiểm duyệt).
5. **Thiết kế Sơ đồ Hoạt động (Activity Diagrams)** ([04-Activity-Diagrams.md](Documentation/04-Activity-Diagrams.md)):
   - Thiết kế 8 sơ đồ luồng hoạt động phân vai (Swimlane): Đăng ký tài xế, Đăng ký phương tiện, Đăng chuyến, Tìm kiếm chuyến, Nhận chuyến FCFS (chống trùng), Xem thông tin tài xế, Quản lý quá trình vận chuyển (9 trạng thái) và Admin kiểm duyệt.
6. **Thiết kế Cơ sở dữ liệu SQL Server** ([05-Database-Design.md](Documentation/05-Database-Design.md)):
   - Xây dựng ERD và đặc tả chi tiết **16 bảng nghiệp vụ**: đủ 13 bảng dự kiến (`AspNetUsers`, `Drivers`, `Shippers`, `Vehicles`, `VehicleTypes`, `DriverDocuments`, `Shipments`, `ShipmentRequirements`, `Bookings`, `ShipmentStatusHistories`, `Notifications`, `Reviews`, `Complaints`) và đề xuất bổ sung 3 bảng có giải thích lý do (`VehicleBodyTypes`, `LoadCapacities`, `AdminAuditLogs`).
   - Tách độc lập thuộc tính loại xe, tải trọng, kiểu thùng, kích thước thùng và Container `20ft/40ft`; thiết kế `RowVersion` + Filtered Unique Index `UX_Bookings_Shipment_Active` chống nhận trùng; định nghĩa chiến lược `DeleteBehavior.Restrict` tránh lỗi Multiple Cascade Paths trên SQL Server.
7. **Cấu trúc chức năng & Vấn đề kỹ thuật trước khi lập trình** ([06-Functional-Structure-And-Risks.md](Documentation/06-Functional-Structure-And-Risks.md)):
   - Lập bản đồ phân rã `Areas / Controllers / Actions` kèm quyền truy cập Backend.
   - Xác định 10 rủi ro/vấn đề trọng yếu cần xử lý trước khi code (`global.json` pin .NET 8, bảo mật Connection String qua `user-secrets`, Multiple Cascade Paths, Concurrency FCFS, Backend Vehicle Matching, bảo mật lưu trữ `DriverDocuments` ngoài `wwwroot`, chuẩn hóa Tỉnh/Thành phố, tạo Admin an toàn, đồng bộ hủy Booking, bảo mật SignalR).

### Giai đoạn 2 – Khởi tạo Project & Giao diện Nền tảng (Hoàn thành)

1. **Cố định SDK & Khởi tạo Project:** Tạo `global.json` cố định `.NET SDK 8.0.425` (LTS), khởi tạo `TruckLink.sln` và project ASP.NET Core MVC `TruckLink/TruckLink.csproj` (`net8.0`), tích hợp sẵn Bootstrap v5.1.0.
2. **Tổ chức Cấu trúc Thư mục & Routing:** Thiết lập `Areas/Driver`, `Areas/Shipper`, `Areas/Admin`, `Data/`, `Services/`, `ViewModels/`, `Views/`, `wwwroot/images/`; cấu hình route `areas` trước route mặc định trong `Program.cs`.
3. **Controllers & ViewModels mức giao diện:**
   - `HomeController`: Trang chủ (`Index`), Giới thiệu (`About`), Liên hệ (`Contact` GET/POST kèm kiểm tra `ContactFormViewModel`).
   - `AccountController`: Đăng nhập (`Login`) và Đăng ký (`Register` hỗ trợ `?role=Driver` / `?role=Shipper`, ẩn/hiện trường địa chỉ cho Chủ hàng) ở mức giao diện, kiểm tra validation đầu vào (chưa tích hợp Identity thật theo đúng phạm vi Giai đoạn 2).
4. **Giao diện Nền tảng Logistics (Bootstrap 5 + Responsive):**
   - Thiết kế bộ nhận diện tông xanh Navy – Trắng – Xanh Dương (`trucklink-logo.svg`, `hero-dispatch.svg`, `site.css`, `site.js`, `_Layout.cshtml`, `_Header.cshtml`, `_Footer.cshtml`).
   - Hoàn thiện Trang chủ (Logo, Navigation, Banner giới thiệu, Khu vực dịch vụ, Lợi ích Chủ hàng & Tài xế, Quy trình 4 bước, CTA, Footer), Giới thiệu, Liên hệ, Đăng nhập và Đăng ký.
5. **Kiểm tra Build & Trình duyệt:** `dotnet build TruckLink.sln` đạt **0 lỗi, 0 cảnh báo**; kiểm tra trực quan trên trình duyệt tại Desktop (`1280x800`), Tablet (`768x1024`) và Mobile (`390x844`) không tràn ngang, tương tác form/menu hoạt động ổn định.

### Giai đoạn 3 – Thiết kế Database & Kết nối SQL Server (Hoàn thành)

1. **Kết nối SQL Server an toàn:** Cài đặt EF Core 8 (`8.0.11`) và Identity EF Core; lưu chuỗi kết nối `.\SQLEXPRESS` (`TruckLinkDb`) bằng `dotnet user-secrets` (`appsettings.json` chỉ chứa placeholder rỗng).
2. **Xây dựng Mô hình Dữ liệu:** Tạo **10 Enum** (`Models/Enums/`) và **16 Entity** (`Models/Entities/`), tách độc lập `VehicleTypes`, `VehicleBodyTypes`, `LoadCapacities` và `ContainerSizeFeet` (`20`/`40`/`45` feet).
3. **Fluent API & Chống xung đột:** Tạo `ApplicationDbContext` cùng `Data/Configurations/` (thiết lập `HasPrecision`, 23 Check Constraints, `DeleteBehavior.Restrict` chống Multiple Cascade Paths, `RowVersion` trên `Shipments`, và Filtered Unique Index `UX_Bookings_Shipment_Active` + `UX_Vehicles_LicensePlate_Active`).
4. **Migration & Seed Data:** Tạo và cập nhật Migration `InitialCreate` tạo thành công **23 bảng** (39 khóa ngoại) trên SQL Server Express; seed 3 Roles (`Driver`, `Shipper`, `Admin`), 5 `VehicleTypes`, 8 `VehicleBodyTypes` và 9 `LoadCapacities` (không seed mật khẩu Admin yếu; `AspNetUsers` có 0 bản ghi).

### Giai đoạn 4 – Đăng ký, Đăng nhập & Phân quyền (Hoàn thành)

1. **ASP.NET Core Identity & Bảo mật:** Cấu hình mật khẩu mạnh, Lockout 5 lần sai, `VietnameseIdentityErrorDescriber`, Cookie `HttpOnly`/`SameSite=Lax`, chống CSRF và `AdminBootstrapper` tạo Admin an toàn từ `dotnet user-secrets` (`AdminSeed`).
2. **Nghiệp vụ Đăng ký, Đăng nhập & Đăng xuất (`AccountController`):** Đăng ký `Driver` hoặc `Shipper` trong Transaction (cấm tự đăng ký `Admin`), đăng nhập email/mật khẩu + Remember Me + kiểm tra `IsActive`, đăng xuất `POST`, trang `AccessDenied` (HTTP 403).
3. **Phân quyền 3 Role & Layout Dashboard:** Tạo `_DashboardLayout.cshtml`, `_DashboardMenu.cshtml` và `DashboardController` riêng cho `Areas/Driver`, `Areas/Shipper`, `Areas/Admin` bảo vệ bằng `[Authorize(Roles = ...)]`.
4. **Kiểm thử tự động (`TruckLink.Tests`):** Khởi tạo project test xUnit + `WebApplicationFactory` chạy trên DB test `TruckLinkDb_Test`; **6/6 test passed** (`Phase4AuthTests`).

### Giai đoạn 5 – Phân hệ Tài xế & Quản lý Phương tiện (Hoàn thành)

1. **Lưu trữ Tệp & Bảo mật Tài liệu:** Xây dựng `IFileStorageService` kiểm tra định dạng, dung lượng (≤ 5 MB) và magic bytes; lưu giấy tờ nhạy cảm ngoài `wwwroot` (`App_Data/private-docs`) và kiểm tra quyền chủ sở hữu / `Admin` qua `FilesController`.
2. **Driver Dashboard & Hồ sơ (`Areas/Driver`):** Hiển thị trạng thái xác minh, KPI chuyến đang chạy/hoàn thành, xe đã duyệt, chuyến mới mở và thông báo; cập nhật thông tin cá nhân, GPLX, ảnh đại diện và nộp CCCD/GPLX.
3. **Quản lý Đa phương tiện (`VehiclesController`):** Hỗ trợ thêm/sửa/xóa mềm/xem chi tiết nhiều xe với thuộc tính độc lập (loại xe, kiểu thùng, tải trọng, kích thước, thể tích, Container 20ft/40ft/45ft, ảnh đăng ký & đăng kiểm); tự động đặt lại `Pending` khi sửa thông số lõi; chặn sửa/xóa chéo giữa các tài xế (`8/8` test passed).

### Giai đoạn 6 – Phân hệ Chủ hàng & Đăng chuyến (Hoàn thành)

1. **Shipper Dashboard & Hồ sơ (`Areas/Shipper`):** Thống kê 6 nhóm chỉ số chuyến từ SQL Server (Tổng chuyến, Đang tìm xe, Đã có tài xế, Đang vận chuyển, Hoàn thành, Đã hủy); cập nhật hồ sơ cá nhân/doanh nghiệp, MST, địa chỉ, SĐT và ảnh đại diện.
2. **Đăng & Quản lý Chuyến hàng (`ShipmentsController`):** Biểu mẫu đăng chuyến đầy đủ 3 nhóm dữ liệu (Hàng hóa, Vận chuyển dùng danh mục 63 Tỉnh/Thành phố, Yêu cầu phương tiện tách độc lập + Container 20ft/40ft/45ft); lọc theo trạng thái, ngày và từ khóa có phân trang; sửa khi còn `Open`, hủy kèm lý do; bảo mật ẩn thông tin tài xế khi chưa nhận chuyến và kiểm soát quyền sở hữu (`10/10` test passed).

### Giai đoạn 7 – Marketplace Tìm kiếm & Lọc Chuyến cho Tài xế (Hoàn thành)

1. **Dịch vụ Matching Phương tiện (`IVehicleMatchingService`):** Đối chiếu tại tầng Backend theo loại xe, kiểu thùng, tải trọng tối thiểu, Container (20ft/40ft/45ft) và kích thước/thể tích thùng; dịch bộ lọc thành SQL `EXISTS` subquery hiệu năng cao.
2. **Marketplace (`Areas/Driver/MarketplaceController`):** Hiển thị chuyến `Open` phân trang server-side; lọc đa tiêu chí (Tỉnh đi/đến, loại xe, kiểu thùng, tải trọng, giá cước, ngày lấy hàng, loại hàng, lọc theo xe đã duyệt); sắp xếp theo giá/ngày đăng/ngày lấy; chi tiết chuyến đánh giá mức tương thích từng xe (`10/10` test passed).

### Giai đoạn 8 – Nhận chuyến FCFS & Quản lý Đặt chuyến (Hoàn thành)

1. **Dịch vụ Đặt chuyến chống xung đột (`IBookingService`):** Triển khai cơ chế First-Come, First-Served trong Transaction kết hợp `RowVersion` và Filtered Unique Index `UX_Bookings_Shipment_Active`; kiểm tra đủ 7 điều kiện/trường hợp lỗi (xác minh tài xế, quyền sở hữu xe, trạng thái xe, matching, chuyến đã nhận/hủy, xung đột đồng thời, lỗi DB).
2. **Thông báo & Lịch sử Đặt chuyến:** Tạo `INotificationService`, `NotificationsController` (đánh dấu đã đọc, đếm chưa đọc trên header) và `TripsController` cho Tài xế; mở hiển thị thông tin tài xế (họ tên, SĐT, ảnh, biển số, tải trọng) cho Chủ hàng chỉ sau khi nhận chuyến thành công (`12/12` test passed, gồm test 4 tài xế nhận cùng lúc).

### Giai đoạn 9 – Quản lý Quá trình Vận chuyển (Hoàn thành)

1. **Dịch vụ Vòng đời 9 Trạng thái (`IShipmentLifecycleService`):** Áp đặt chặt chẽ ma trận chuyển trạng thái hợp lệ (`Open → Assigned → GoingToPickup → PickedUp → InTransit → Delivered → Completed`, `Cancelled`, `Disputed`), chặn nhảy cóc và chặn hoàn thành khi chưa giao hàng.
2. **Thao tác Tài xế & Chủ hàng:** Tài xế cập nhật từng chặng trên giao diện tối ưu điện thoại kèm tải ảnh xác nhận và ghi chú; Chủ hàng xem lịch sử trạng thái/ảnh minh chứng, xác nhận hoàn thành (cập nhật `Booking = Completed`, tăng `CompletedTripsCount`), đánh giá 1–5 sao (`ReviewsController`) và gửi khiếu nại (`ComplaintsController`) (`14/14` test passed).

### Giai đoạn 10 – Trang Quản trị Admin (Hoàn thành)

1. **Dashboard & Biểu đồ (`Areas/Admin/DashboardController`):** Hiển thị 8 chỉ số KPI từ SQL Server kèm biểu đồ 14 ngày gần nhất và cơ cấu trạng thái chuyến bằng Chart.js cục bộ (`chart.umd.min.js`).
2. **Kiểm duyệt & Giám sát Toàn sàn:** Quản lý/Duyệt/Từ chối/Khóa Tài xế, Chủ hàng, Phương tiện; CRUD bật/tắt danh mục `VehicleTypes`, `VehicleBodyTypes`, `LoadCapacities`; giám sát & hủy chuyến vi phạm; xử lý khiếu nại và chốt tranh chấp `Disputed`; lưu vết đầy đủ vào `AdminAuditLogs` (`15/15` test passed).

---

## 5. Cấu trúc Thư mục Hiện tại

```text
DALN/
├── .gitignore
├── global.json                                 # Cố định .NET SDK 8.0.425 LTS
├── TruckLink.sln                               # Solution chính
├── README.md                                   # Tổng hợp thông tin dự án & tiến độ thực hiện
├── Documentation/                              # Tài liệu phân tích & thiết kế (Giai đoạn 1)
└── TruckLink/
    ├── Areas/                                  # Driver, Shipper, Admin (khung phân hệ)
    ├── Controllers/                            # HomeController, AccountController
    ├── Data/
    │   ├── Configurations/                     # Fluent API cho toàn bộ Entity
    │   ├── Migrations/                         # InitialCreate migration
    │   ├── ApplicationDbContext.cs
    │   └── SeedData.cs
    ├── Models/
    │   ├── Entities/                           # 16 Entity nghiệp vụ + ApplicationUser
    │   ├── Enums/                              # 10 Enum chuẩn hóa
    │   └── ErrorViewModel.cs
    ├── Services/                               # Thư mục tầng nghiệp vụ (Giai đoạn 4+)
    ├── ViewModels/                             # ContactFormViewModel, LoginUiViewModel, RegisterUiViewModel
    ├── Views/                                  # _Layout, _Header, _Footer, Home/*, Account/*
    ├── wwwroot/                                # css/site.css, js/site.js, images/*.svg, lib/bootstrap
    └── Program.cs
```

---

## 6. Cách Chạy & Kiểm tra

- **Cấu hình chuỗi kết nối & cập nhật Database (trên máy mới):**
  ```powershell
  dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=TruckLinkDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;" --project TruckLink/TruckLink.csproj
  dotnet ef database update --project TruckLink/TruckLink.csproj
  ```
- **Chạy website cục bộ:**
  ```powershell
  dotnet run --project TruckLink/TruckLink.csproj --urls http://localhost:5080
  ```
  Sau đó mở Chrome truy cập `http://localhost:5080`.
- **Xem tài liệu thiết kế:** Mở thư mục dự án bằng **VS Code**, mở bất kỳ file `.md` nào trong `Documentation/` và nhấn `Ctrl + Shift + V` (cài extension **Markdown Preview Mermaid Support** để xem đầy đủ sơ đồ Mermaid).
