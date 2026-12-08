# Tài liệu Thiết kế Cơ sở dữ liệu (Database Design) – TruckLink

> **Phiên bản:** 1.0  
> **Hệ quản trị CSDL:** Microsoft SQL Server Express (`.\SQLEXPRESS`)  
> **ORM:** Entity Framework Core 8 + ASP.NET Core Identity (`Code-First Migrations`)

---

## 1. Tổng quan & Giải thích Đề xuất Mở rộng Bảng

Hệ thống sử dụng toàn bộ **13 bảng dự kiến** (`AspNetUsers` [Users], `Drivers`, `Shippers`, `Vehicles`, `VehicleTypes`, `DriverDocuments`, `Shipments`, `ShipmentRequirements`, `Bookings`, `ShipmentStatusHistories`, `Notifications`, `Reviews`, `Complaints`), các bảng chuẩn của **ASP.NET Core Identity** (`AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`), và **đề xuất bổ sung thêm 3 bảng** sau (tổng cộng 16 bảng nghiệp vụ cốt lõi):

1. **`VehicleBodyTypes` (Kiểu thùng xe độc lập):**
   - *Lý do:* Quy tắc nghiệp vụ yêu cầu "tải trọng và kiểu thùng xe phải được quản lý độc lập" và "không gộp tất cả vào một trường duy nhất". Tách thành bảng danh mục giúp Admin dễ dàng thêm/sửa các kiểu thùng (`Mui bạt`, `Thùng kín`, `Cánh dơi`, `Đông lạnh`, `Xe sàn`, `Thùng ben`...) và dùng chung chuẩn xác giữa hồ sơ xe (`Vehicles`) và yêu cầu chuyến (`ShipmentRequirements`).
2. **`LoadCapacities` (Danh mục Tải trọng tham khảo):**
   - *Lý do:* Hỗ trợ chuẩn hóa các mức tải trọng phổ biến (`1 tấn`, `2 tấn`, `5 tấn`, `8 tấn`, `10 tấn`, `15 tấn`, `20 tấn`, `30 tấn`...) để hiển thị trên bộ lọc Marketplace và form đăng ký/đăng chuyến, đồng thời cho phép Admin mở rộng danh mục ở Giai đoạn 5–10. Bên cạnh khóa ngoại tham khảo `LoadCapacityId`, bảng `Vehicles` vẫn lưu `PayloadCapacityTons` (`decimal(6,2)`) và `ShipmentRequirements` lưu `MinPayloadTons` (`decimal(6,2)`) để tính toán so sánh số học chính xác khi matching.
3. **`AdminAuditLogs` (Nhật ký Kiểm toán Quản trị):**
   - *Lý do:* Giai đoạn 10 yêu cầu các thao tác quan trọng của Admin (duyệt/từ chối/khóa tài xế, chủ hàng, phương tiện, hủy chuyến, giải quyết khiếu nại) phải được ghi nhận phục vụ kiểm tra và truy vết bảo mật.

### Cách biểu diễn Container 20 feet / 40 feet & Kích thước Phương tiện
- `VehicleTypes` có cờ `SupportsContainer` (`bit`) để nhận biết loại phương tiện có chở container (như `Xe đầu kéo`, `Xe container`).
- `Vehicles` có cột độc lập `ContainerSizeFeet` (`int NULL`, `CHECK IN (20, 40, 45)`) và `ShipmentRequirements` có cột tương ứng `RequiredContainerSizeFeet` (`int NULL`, `CHECK IN (20, 40, 45)`).
- Thông số kích thước thùng (`LengthMeters`, `WidthMeters`, `HeightMeters`) và thể tích (`CargoVolumeM3`) được tách thành các cột số thực riêng biệt để Backend đối chiếu chính xác với yêu cầu kích thước chuyến hàng.

---

## 2. Sơ đồ Thực thể Kết hợp (ERD)

```mermaid
erDiagram
    AspNetUsers ||--o| Drivers : "1-1 ho so tai xe"
    AspNetUsers ||--o| Shippers : "1-1 ho so chu hang"
    AspNetUsers ||--o{ Notifications : "nhan thong bao"
    AspNetUsers ||--o{ AdminAuditLogs : "admin thuc hien"
    AspNetUsers ||--o{ ShipmentStatusHistories : "nguoi cap nhat"
    AspNetUsers ||--o{ Reviews : "nguoi danh gia"
    AspNetUsers ||--o{ Complaints : "nguoi khieu nai"

    Drivers ||--o{ Vehicles : "so huu nhieu xe"
    Drivers ||--o{ DriverDocuments : "nop giay to"
    Drivers ||--o{ Bookings : "nhan chuyen"
    Drivers ||--o{ Shipments : "duoc gan chinh"

    VehicleTypes ||--o{ Vehicles : "phan loai"
    VehicleBodyTypes ||--o{ Vehicles : "kieu thung"
    LoadCapacities ||--o{ Vehicles : "muc tai trong"

    Vehicles ||--o{ DriverDocuments : "giay to xe"
    Vehicles ||--o{ Bookings : "xe thuc hien"
    Vehicles ||--o{ Shipments : "xe duoc gan"

    Shippers ||--o{ Shipments : "dang nhieu chuyen"

    Shipments ||--|| ShipmentRequirements : "1-1 yeu cau xe"
    Shipments ||--o{ Bookings : "lich su dat chuyen"
    Shipments ||--o{ ShipmentStatusHistories : "nhat ky trang thai"
    Shipments ||--o{ Reviews : "danh gia chuyen"
    Shipments ||--o{ Complaints : "khieu nai chuyen"

    VehicleTypes ||--o{ ShipmentRequirements : "yeu cau loai xe"
    VehicleBodyTypes ||--o{ ShipmentRequirements : "yeu cau thung"

    AspNetUsers {
        nvarchar Id PK "nvarchar(450)"
        nvarchar Email "nvarchar(256) UQ"
        nvarchar PhoneNumber "nvarchar(20)"
        nvarchar FullName "nvarchar(150) NOT NULL"
        nvarchar AvatarUrl "nvarchar(500)"
        nvarchar Address "nvarchar(300)"
        bit IsActive "bit DEFAULT 1"
        datetime2 CreatedAt "datetime2 NOT NULL"
    }

    Drivers {
        int Id PK "IDENTITY"
        nvarchar UserId FK "nvarchar(450) UQ"
        nvarchar IdentityNumber "nvarchar(20)"
        nvarchar LicenseNumber "nvarchar(30)"
        nvarchar LicenseClass "nvarchar(10)"
        date LicenseExpiryDate "date"
        int YearsOfExperience "int"
        tinyint VerificationStatus "0=Pending,1=Verified,2=Rejected,3=Suspended"
        nvarchar RejectionReason "nvarchar(500)"
        datetime2 VerifiedAt "datetime2"
        nvarchar VerifiedByUserId FK "nvarchar(450)"
        decimal AverageRating "decimal(3,2)"
        int CompletedTripsCount "int DEFAULT 0"
    }

    Shippers {
        int Id PK "IDENTITY"
        nvarchar UserId FK "nvarchar(450) UQ"
        nvarchar CompanyName "nvarchar(200)"
        tinyint ShipperType "1=Ca nhan,2=Doanh nghiep"
        nvarchar TaxCode "nvarchar(30)"
        nvarchar BusinessAddress "nvarchar(300)"
        nvarchar ContactPhone "nvarchar(20)"
        tinyint VerificationStatus "0=Pending,1=Verified,2=Rejected,3=Suspended"
        decimal AverageRating "decimal(3,2)"
    }

    VehicleTypes {
        int Id PK "IDENTITY"
        nvarchar Code "nvarchar(50) UQ"
        nvarchar Name "nvarchar(100) NOT NULL"
        bit SupportsContainer "bit DEFAULT 0"
        bit IsActive "bit DEFAULT 1"
        int DisplayOrder "int DEFAULT 0"
    }

    VehicleBodyTypes {
        int Id PK "IDENTITY"
        nvarchar Code "nvarchar(50) UQ"
        nvarchar Name "nvarchar(100) NOT NULL"
        bit IsActive "bit DEFAULT 1"
        int DisplayOrder "int DEFAULT 0"
    }

    LoadCapacities {
        int Id PK "IDENTITY"
        nvarchar Label "nvarchar(50) NOT NULL"
        decimal WeightTons "decimal(6,2) UQ"
        bit IsActive "bit DEFAULT 1"
        int DisplayOrder "int DEFAULT 0"
    }

    Vehicles {
        int Id PK "IDENTITY"
        int DriverId FK "NOT NULL"
        nvarchar LicensePlate "nvarchar(20) NOT NULL"
        int VehicleTypeId FK "NOT NULL"
        int BodyTypeId FK "NOT NULL"
        int LoadCapacityId FK "NULL"
        decimal PayloadCapacityTons "decimal(6,2) NOT NULL"
        int ContainerSizeFeet "int NULL (20/40/45)"
        decimal LengthMeters "decimal(5,2)"
        decimal WidthMeters "decimal(5,2)"
        decimal HeightMeters "decimal(5,2)"
        decimal CargoVolumeM3 "decimal(7,2)"
        tinyint VerificationStatus "0=Pending,1=Verified,2=Rejected,3=Locked"
        bit IsAvailable "bit DEFAULT 1"
        bit IsDeleted "bit DEFAULT 0"
    }

    DriverDocuments {
        int Id PK "IDENTITY"
        int DriverId FK "NOT NULL"
        int VehicleId FK "NULL"
        tinyint DocumentType "1=CCCD,2=GPLX,3=DangKy,4=DangKiem"
        nvarchar FilePath "nvarchar(500) NOT NULL"
        tinyint Status "0=Pending,1=Approved,2=Rejected"
        datetime2 UploadedAt "datetime2 NOT NULL"
    }

    Shipments {
        int Id PK "IDENTITY"
        nvarchar ShipmentCode "nvarchar(30) UQ"
        int ShipperId FK "NOT NULL"
        int AssignedDriverId FK "NULL"
        int AssignedVehicleId FK "NULL"
        nvarchar CargoName "nvarchar(200) NOT NULL"
        nvarchar CargoType "nvarchar(100) NOT NULL"
        decimal WeightTons "decimal(6,2) NOT NULL"
        nvarchar PickupProvince "nvarchar(100) NOT NULL"
        nvarchar DeliveryProvince "nvarchar(100) NOT NULL"
        datetime2 PickupTime "datetime2 NOT NULL"
        decimal OfferedPrice "decimal(14,2) NOT NULL"
        tinyint Status "0..8 (9 trang thai)"
        rowversion RowVersion "Concurrency Token"
    }

    ShipmentRequirements {
        int Id PK "IDENTITY"
        int ShipmentId FK "UQ NOT NULL"
        int RequiredVehicleTypeId FK "NOT NULL"
        int RequiredBodyTypeId FK "NULL"
        decimal MinPayloadTons "decimal(6,2) NOT NULL"
        int RequiredContainerSizeFeet "int NULL"
        decimal MinLengthMeters "decimal(5,2)"
        decimal MinVolumeM3 "decimal(7,2)"
    }

    Bookings {
        int Id PK "IDENTITY"
        int ShipmentId FK "NOT NULL"
        int DriverId FK "NOT NULL"
        int VehicleId FK "NOT NULL"
        decimal AcceptedPrice "decimal(14,2) NOT NULL"
        tinyint Status "1=Active,2=Completed,3=Cancelled"
        datetime2 BookedAt "datetime2 NOT NULL"
    }

    ShipmentStatusHistories {
        int Id PK "IDENTITY"
        int ShipmentId FK "NOT NULL"
        nvarchar ChangedByUserId FK "nvarchar(450) NOT NULL"
        tinyint OldStatus "tinyint NULL"
        tinyint NewStatus "tinyint NOT NULL"
        nvarchar Note "nvarchar(1000)"
        nvarchar ProofImageUrl "nvarchar(500)"
        datetime2 ChangedAt "datetime2 NOT NULL"
    }

    Notifications {
        int Id PK "IDENTITY"
        nvarchar UserId FK "nvarchar(450) NOT NULL"
        nvarchar Title "nvarchar(200) NOT NULL"
        nvarchar Message "nvarchar(1000) NOT NULL"
        tinyint Type "tinyint NOT NULL"
        bit IsRead "bit DEFAULT 0"
        datetime2 CreatedAt "datetime2 NOT NULL"
    }

    Reviews {
        int Id PK "IDENTITY"
        int ShipmentId FK "NOT NULL"
        nvarchar ReviewerUserId FK "nvarchar(450) NOT NULL"
        nvarchar RevieweeUserId FK "nvarchar(450) NOT NULL"
        tinyint Rating "CHECK 1..5"
        nvarchar Comment "nvarchar(1000)"
        datetime2 CreatedAt "datetime2 NOT NULL"
    }

    Complaints {
        int Id PK "IDENTITY"
        int ShipmentId FK "NOT NULL"
        nvarchar ReporterUserId FK "nvarchar(450) NOT NULL"
        nvarchar AgainstUserId FK "nvarchar(450) NULL"
        tinyint Category "tinyint NOT NULL"
        nvarchar Title "nvarchar(200) NOT NULL"
        tinyint Status "0=Open,1=Investigating,2=Resolved,3=Rejected"
        datetime2 CreatedAt "datetime2 NOT NULL"
    }

    AdminAuditLogs {
        int Id PK "IDENTITY"
        nvarchar AdminUserId FK "nvarchar(450) NOT NULL"
        nvarchar Action "nvarchar(100) NOT NULL"
        nvarchar TargetEntity "nvarchar(100) NOT NULL"
        nvarchar TargetEntityId "nvarchar(100) NOT NULL"
        nvarchar Reason "nvarchar(500)"
        datetime2 CreatedAt "datetime2 NOT NULL"
    }
```

---

## 3. Đặc tả Chi tiết Từng Bảng Dữ liệu

### 3.1. Bảng `AspNetUsers` (Kế thừa `IdentityUser`)
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `nvarchar(450)` | NO | PK | GUID string | Khóa chính Identity |
| `UserName` | `nvarchar(256)` | YES | UQ | Identity chuẩn | Trùng với Email đăng nhập |
| `Email` | `nvarchar(256)` | NO | UQ | `NormalizedEmail` unique | Email đăng nhập duy nhất |
| `PasswordHash` | `nvarchar(max)` | NO | — | PBKDF2 hash | Mật khẩu đã băm |
| `PhoneNumber` | `nvarchar(20)` | YES | — | — | Số điện thoại liên hệ |
| `FullName` | `nvarchar(150)` | NO | — | — | Họ tên đầy đủ hoặc tên đại diện |
| `AvatarUrl` | `nvarchar(500)` | YES | — | — | Đường dẫn ảnh đại diện |
| `Address` | `nvarchar(300)` | YES | — | — | Địa chỉ liên hệ chung |
| `IsActive` | `bit` | NO | — | `1` | `0` nếu bị Admin khóa tài khoản |
| `CreatedAt` | `datetime2` | NO | — | `SYSUTCDATETIME()` | Thời điểm tạo tài khoản |
| `UpdatedAt` | `datetime2` | YES | — | — | Thời điểm cập nhật gần nhất |

*(Các bảng chuẩn đi kèm của Identity: `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`.)*

### 3.2. Bảng `Drivers`
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `int` | NO | PK | `IDENTITY(1,1)` | Khóa chính tài xế |
| `UserId` | `nvarchar(450)` | NO | FK, UQ | FK -> `AspNetUsers(Id)` | Liên kết 1-1 với tài khoản |
| `IdentityNumber` | `nvarchar(20)` | YES | — | — | Số CMND / CCCD |
| `LicenseNumber` | `nvarchar(30)` | YES | — | — | Số giấy phép lái xe |
| `LicenseClass` | `nvarchar(10)` | YES | — | VD: `B2`, `C`, `FC` | Hạng bằng lái |
| `LicenseExpiryDate` | `date` | YES | — | — | Ngày hết hạn GPLX |
| `YearsOfExperience` | `int` | YES | — | `>= 0` | Số năm kinh nghiệm |
| `VerificationStatus` | `tinyint` | NO | — | `0` (`Pending`) | `0=Pending, 1=Verified, 2=Rejected, 3=Suspended` |
| `RejectionReason` | `nvarchar(500)` | YES | — | — | Lý do từ chối/khóa từ Admin |
| `VerifiedAt` | `datetime2` | YES | — | — | Thời điểm được duyệt |
| `VerifiedByUserId` | `nvarchar(450)` | YES | FK | FK -> `AspNetUsers(Id)` | Admin thực hiện duyệt |
| `AverageRating` | `decimal(3,2)` | NO | — | `0.00` (`0..5`) | Điểm đánh giá trung bình |
| `CompletedTripsCount` | `int` | NO | — | `0` (`>= 0`) | Số chuyến đã hoàn thành |
| `CreatedAt` | `datetime2` | NO | — | `SYSUTCDATETIME()` | Ngày tạo |
| `UpdatedAt` | `datetime2` | YES | — | — | Ngày cập nhật |

### 3.3. Bảng `Shippers`
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `int` | NO | PK | `IDENTITY(1,1)` | Khóa chính chủ hàng |
| `UserId` | `nvarchar(450)` | NO | FK, UQ | FK -> `AspNetUsers(Id)` | Liên kết 1-1 với tài khoản |
| `CompanyName` | `nvarchar(200)` | YES | — | — | Tên doanh nghiệp (hoặc tên cá nhân) |
| `ShipperType` | `tinyint` | NO | — | `1` | `1=Cá nhân, 2=Doanh nghiệp` |
| `TaxCode` | `nvarchar(30)` | YES | — | — | Mã số thuế (nếu là doanh nghiệp) |
| `BusinessAddress` | `nvarchar(300)` | NO | — | — | Địa chỉ giao dịch chính |
| `ContactPhone` | `nvarchar(20)` | NO | — | — | SĐT liên hệ điều phối hàng |
| `VerificationStatus` | `tinyint` | NO | — | `0` (`Pending`) | `0=Pending, 1=Verified, 2=Rejected, 3=Suspended` |
| `RejectionReason` | `nvarchar(500)` | YES | — | — | Lý do từ chối/khóa |
| `VerifiedAt` | `datetime2` | YES | — | — | Thời điểm duyệt |
| `VerifiedByUserId` | `nvarchar(450)` | YES | FK | FK -> `AspNetUsers(Id)` | Admin thực hiện duyệt |
| `AverageRating` | `decimal(3,2)` | NO | — | `0.00` | Điểm đánh giá trung bình |
| `CreatedAt` | `datetime2` | NO | — | `SYSUTCDATETIME()` | Ngày tạo |
| `UpdatedAt` | `datetime2` | YES | — | — | Ngày cập nhật |

### 3.4. Bảng Danh mục `VehicleTypes`
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `int` | NO | PK | `IDENTITY(1,1)` | Khóa chính loại xe |
| `Code` | `nvarchar(50)` | NO | UQ | VD: `TRUCK`, `TRACTOR`, `CONTAINER` | Mã chuẩn hóa |
| `Name` | `nvarchar(100)` | NO | — | VD: `Xe tải`, `Xe đầu kéo`, `Xe container` | Tên hiển thị tiếng Việt |
| `SupportsContainer` | `bit` | NO | — | `0` | `1` nếu hỗ trợ khai báo Container 20ft/40ft |
| `Description` | `nvarchar(300)` | YES | — | — | Mô tả thêm |
| `IsActive` | `bit` | NO | — | `1` | Hiển thị lựa chọn |
| `DisplayOrder` | `int` | NO | — | `0` | Thứ tự sắp xếp |

### 3.5. Bảng Danh mục `VehicleBodyTypes` *(Đề xuất bổ sung)*
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `int` | NO | PK | `IDENTITY(1,1)` | Khóa chính kiểu thùng |
| `Code` | `nvarchar(50)` | NO | UQ | VD: `TARPAULIN`, `CLOSED_BOX` | Mã chuẩn hóa |
| `Name` | `nvarchar(100)` | NO | — | VD: `Mui bạt`, `Thùng kín`, `Cánh dơi`, `Đông lạnh`, `Xe sàn`, `Thùng ben` | Tên kiểu thùng tiếng Việt |
| `Description` | `nvarchar(300)` | YES | — | — | Mô tả quy cách thùng |
| `IsActive` | `bit` | NO | — | `1` | Hiển thị lựa chọn |
| `DisplayOrder` | `int` | NO | — | `0` | Thứ tự sắp xếp |

### 3.6. Bảng Danh mục `LoadCapacities` *(Đề xuất bổ sung)*
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `int` | NO | PK | `IDENTITY(1,1)` | Khóa chính mức tải trọng |
| `Label` | `nvarchar(50)` | NO | — | VD: `1 tấn`, `2 tấn`, `5 tấn`, `8 tấn`, `10 tấn` | Nhãn hiển thị |
| `WeightTons` | `decimal(6,2)` | NO | UQ | `> 0` | Giá trị quy đổi theo tấn |
| `IsActive` | `bit` | NO | — | `1` | Hiển thị trên bộ lọc |
| `DisplayOrder` | `int` | NO | — | `0` | Thứ tự sắp xếp |

### 3.7. Bảng `Vehicles`
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `int` | NO | PK | `IDENTITY(1,1)` | Khóa chính phương tiện |
| `DriverId` | `int` | NO | FK | FK -> `Drivers(Id)` | Chủ sở hữu phương tiện |
| `LicensePlate` | `nvarchar(20)` | NO | UQ* | Filtered UQ (`IsDeleted = 0`) | Biển số xe chuẩn hóa chữ hoa |
| `VehicleTypeId` | `int` | NO | FK | FK -> `VehicleTypes(Id)` | Loại phương tiện |
| `BodyTypeId` | `int` | NO | FK | FK -> `VehicleBodyTypes(Id)` | Kiểu thùng xe độc lập |
| `LoadCapacityId` | `int` | YES | FK | FK -> `LoadCapacities(Id)` | Mức tải trọng danh mục |
| `PayloadCapacityTons` | `decimal(6,2)` | NO | — | `CHECK > 0` | Tải trọng chở hàng thực tế (tấn) |
| `ContainerSizeFeet` | `int` | YES | — | `CHECK IN (20, 40, 45)` | Kích thước Container (`20` / `40` feet) nếu có |
| `LengthMeters` | `decimal(5,2)` | YES | — | `> 0` | Chiều dài lòng thùng (m) |
| `WidthMeters` | `decimal(5,2)` | YES | — | `> 0` | Chiều rộng lòng thùng (m) |
| `HeightMeters` | `decimal(5,2)` | YES | — | `> 0` | Chiều cao lòng thùng (m) |
| `CargoVolumeM3` | `decimal(7,2)` | YES | — | `> 0` | Thể tích chứa hàng (`m³`) |
| `Brand` | `nvarchar(100)` | YES | — | — | Hãng xe (Hino, Isuzu, Hyundai...) |
| `ManufactureYear` | `int` | YES | — | `1980..2100` | Năm sản xuất |
| `VehicleImageUrl` | `nvarchar(500)` | YES | — | — | Đường dẫn ảnh chụp phương tiện |
| `RegistrationCertUrl` | `nvarchar(500)` | YES | — | — | Đường dẫn ảnh giấy đăng ký xe |
| `InspectionCertUrl` | `nvarchar(500)` | YES | — | — | Đường dẫn ảnh giấy đăng kiểm |
| `InspectionExpiryDate` | `date` | YES | — | — | Ngày hết hạn đăng kiểm |
| `VerificationStatus` | `tinyint` | NO | — | `0` (`Pending`) | `0=Pending, 1=Verified, 2=Rejected, 3=Locked` |
| `RejectionReason` | `nvarchar(500)` | YES | — | — | Lý do từ chối hoặc khóa xe |
| `VerifiedAt` | `datetime2` | YES | — | — | Thời điểm duyệt |
| `VerifiedByUserId` | `nvarchar(450)` | YES | FK | FK -> `AspNetUsers(Id)` | Admin duyệt xe |
| `IsAvailable` | `bit` | NO | — | `1` | Tài xế bật/tắt trạng thái sẵn sàng nhận hàng |
| `IsDeleted` | `bit` | NO | — | `0` | Cờ xóa mềm giữ lịch sử chuyến |
| `CreatedAt` | `datetime2` | NO | — | `SYSUTCDATETIME()` | Ngày tạo |
| `UpdatedAt` | `datetime2` | YES | — | — | Ngày cập nhật |

### 3.8. Bảng `DriverDocuments`
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `int` | NO | PK | `IDENTITY(1,1)` | Khóa chính tài liệu |
| `DriverId` | `int` | NO | FK | FK -> `Drivers(Id)` | Tài xế sở hữu |
| `VehicleId` | `int` | YES | FK | FK -> `Vehicles(Id)` | Gắn xe nếu là đăng ký/đăng kiểm |
| `DocumentType` | `tinyint` | NO | — | `1..5` | `1=CCCD, 2=GPLX, 3=Đăng ký xe, 4=Đăng kiểm, 5=Khác` |
| `FilePath` | `nvarchar(500)` | NO | — | — | Đường dẫn lưu nội bộ bảo mật |
| `OriginalFileName` | `nvarchar(255)` | NO | — | — | Tên file gốc để hiển thị |
| `ContentType` | `nvarchar(100)` | NO | — | — | MIME Type |
| `FileSizeBytes` | `bigint` | NO | — | `> 0` | Dung lượng tệp |
| `Status` | `tinyint` | NO | — | `0` (`Pending`) | `0=Pending, 1=Approved, 2=Rejected` |
| `ReviewNote` | `nvarchar(500)` | YES | — | — | Ghi chú kiểm duyệt |
| `UploadedAt` | `datetime2` | NO | — | `SYSUTCDATETIME()` | Thời điểm tải lên |
| `ReviewedAt` | `datetime2` | YES | — | — | Thời điểm kiểm tra |
| `ReviewedByUserId` | `nvarchar(450)` | YES | FK | FK -> `AspNetUsers(Id)` | Admin kiểm tra |

### 3.9. Bảng `Shipments`
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `int` | NO | PK | `IDENTITY(1,1)` | Khóa chính chuyến hàng |
| `ShipmentCode` | `nvarchar(30)` | NO | UQ | VD: `TL-20261209-0001` | Mã vận đơn hiển thị |
| `ShipperId` | `int` | NO | FK | FK -> `Shippers(Id)` | Chủ hàng tạo chuyến |
| `AssignedDriverId` | `int` | YES | FK | FK -> `Drivers(Id)` | Tài xế nhận chính (`NULL` khi `Open`) |
| `AssignedVehicleId` | `int` | YES | FK | FK -> `Vehicles(Id)` | Xe thực hiện chuyến |
| `CargoName` | `nvarchar(200)` | NO | — | — | Tên hàng hóa |
| `CargoType` | `nvarchar(100)` | NO | — | — | Loại hàng (nông sản, VLXD, đông lạnh...) |
| `Description` | `nvarchar(2000)` | YES | — | — | Mô tả chi tiết quy cách hàng |
| `Quantity` | `int` | YES | — | `> 0` | Số lượng kiện/pallet |
| `QuantityUnit` | `nvarchar(50)` | YES | — | — | Đơn vị tính (kiện, bao, tấn, container...) |
| `WeightTons` | `decimal(6,2)` | NO | — | `CHECK > 0` | Tổng khối lượng hàng (tấn) |
| `CargoDimensions` | `nvarchar(100)` | YES | — | — | Kích thước mô tả lô hàng |
| `VolumeM3` | `decimal(7,2)` | YES | — | `> 0` | Thể tích lô hàng (`m³`) |
| `CargoImageUrl` | `nvarchar(500)` | YES | — | — | Ảnh minh họa hàng hóa |
| `PickupProvince` | `nvarchar(100)` | NO | IX | — | Tỉnh/Thành phố điểm lấy hàng |
| `PickupAddress` | `nvarchar(300)` | NO | — | — | Địa chỉ chi tiết điểm lấy |
| `DeliveryProvince` | `nvarchar(100)` | NO | IX | — | Tỉnh/Thành phố điểm giao hàng |
| `DeliveryAddress` | `nvarchar(300)` | NO | — | — | Địa chỉ chi tiết điểm giao |
| `PickupTime` | `datetime2` | NO | IX | — | Thời gian lấy hàng |
| `ExpectedDeliveryTime` | `datetime2` | NO | — | `> PickupTime` | Thời gian giao dự kiến |
| `OfferedPrice` | `decimal(14,2)` | NO | — | `CHECK > 0` | Giá cước đề xuất (VNĐ) |
| `Notes` | `nvarchar(1000)` | YES | — | — | Ghi chú cho tài xế |
| `Status` | `tinyint` | NO | IX | `0` (`Open`) | 9 trạng thái `0..8` |
| `CancellationReason` | `nvarchar(500)` | YES | — | — | Lý do hủy chuyến |
| `CancelledByUserId` | `nvarchar(450)` | YES | FK | FK -> `AspNetUsers(Id)` | Người thực hiện hủy |
| `CancelledAt` | `datetime2` | YES | — | — | Thời điểm hủy |
| `AssignedAt` | `datetime2` | YES | — | — | Thời điểm tài xế nhận chuyến |
| `CompletedAt` | `datetime2` | YES | — | — | Thời điểm hoàn thành |
| `RowVersion` | `rowversion` | NO | — | Concurrency Token | Chống nhận trùng đồng thời FCFS |
| `CreatedAt` | `datetime2` | NO | IX | `SYSUTCDATETIME()` | Ngày đăng chuyến |
| `UpdatedAt` | `datetime2` | YES | — | — | Ngày cập nhật cuối |

### 3.10. Bảng `ShipmentRequirements`
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `int` | NO | PK | `IDENTITY(1,1)` | Khóa chính |
| `ShipmentId` | `int` | NO | FK, UQ | FK -> `Shipments(Id)` | Quan hệ 1-1 với `Shipments` |
| `RequiredVehicleTypeId` | `int` | NO | FK | FK -> `VehicleTypes(Id)` | Loại xe yêu cầu |
| `RequiredBodyTypeId` | `int` | YES | FK | FK -> `VehicleBodyTypes(Id)` | Kiểu thùng yêu cầu (nullable nếu không kén) |
| `MinPayloadTons` | `decimal(6,2)` | NO | — | `CHECK > 0` | Tải trọng xe tối thiểu (tấn) |
| `RequiredContainerSizeFeet` | `int` | YES | — | `CHECK IN (20, 40, 45)` | Yêu cầu Container 20ft/40ft nếu có |
| `MinLengthMeters` | `decimal(5,2)` | YES | — | `> 0` | Chiều dài thùng tối thiểu |
| `MinWidthMeters` | `decimal(5,2)` | YES | — | `> 0` | Chiều rộng thùng tối thiểu |
| `MinHeightMeters` | `decimal(5,2)` | YES | — | `> 0` | Chiều cao thùng tối thiểu |
| `MinVolumeM3` | `decimal(7,2)` | YES | — | `> 0` | Thể tích thùng tối thiểu |
| `SpecialRequirements` | `nvarchar(1000)` | YES | — | — | Yêu cầu đặc biệt (bảo quản lạnh, bạt phủ, bửng nâng...) |

### 3.11. Bảng `Bookings`
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `int` | NO | PK | `IDENTITY(1,1)` | Khóa chính đặt chuyến |
| `ShipmentId` | `int` | NO | FK | FK -> `Shipments(Id)` | Chuyến hàng được đặt |
| `DriverId` | `int` | NO | FK | FK -> `Drivers(Id)` | Tài xế nhận chuyến |
| `VehicleId` | `int` | NO | FK | FK -> `Vehicles(Id)` | Phương tiện được sử dụng |
| `AcceptedPrice` | `decimal(14,2)` | NO | — | `> 0` | Giá cước chốt tại thời điểm nhận |
| `Status` | `tinyint` | NO | — | `1` (`Active`) | `1=Active, 2=Completed, 3=Cancelled` |
| `BookedAt` | `datetime2` | NO | — | `SYSUTCDATETIME()` | Thời gian nhận chuyến |
| `CompletedAt` | `datetime2` | YES | — | — | Thời gian hoàn thành |
| `CancelledAt` | `datetime2` | YES | — | — | Thời gian hủy Booking |
| `CancellationReason` | `nvarchar(500)` | YES | — | — | Lý do hủy |

### 3.12. Bảng `ShipmentStatusHistories`
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `int` | NO | PK | `IDENTITY(1,1)` | Khóa chính |
| `ShipmentId` | `int` | NO | FK | FK -> `Shipments(Id)` | Chuyến hàng liên quan |
| `ChangedByUserId` | `nvarchar(450)` | NO | FK | FK -> `AspNetUsers(Id)` | Người thực hiện chuyển trạng thái |
| `OldStatus` | `tinyint` | YES | — | `NULL` khi mới tạo | Trạng thái trước đó |
| `NewStatus` | `tinyint` | NO | — | `0..8` | Trạng thái mới |
| `Note` | `nvarchar(1000)` | YES | — | — | Ghi chú tiến độ hoặc sự cố |
| `ProofImageUrl` | `nvarchar(500)` | YES | — | — | Ảnh minh chứng lấy hàng / giao hàng |
| `ChangedAt` | `datetime2` | NO | IX | `SYSUTCDATETIME()` | Thời điểm ghi nhận |

### 3.13. Bảng `Notifications`
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `int` | NO | PK | `IDENTITY(1,1)` | Khóa chính thông báo |
| `UserId` | `nvarchar(450)` | NO | FK | FK -> `AspNetUsers(Id)` | Người nhận thông báo |
| `Title` | `nvarchar(200)` | NO | — | — | Tiêu đề ngắn |
| `Message` | `nvarchar(1000)` | NO | — | — | Nội dung thông báo |
| `Type` | `tinyint` | NO | — | `1..6` | Loại thông báo (NewShipment, Booked, StatusChanged, Verification, Complaint, System) |
| `RelatedEntityType` | `nvarchar(50)` | YES | — | — | VD: `Shipment`, `Vehicle`, `Complaint` |
| `RelatedEntityId` | `int` | YES | — | — | ID bản ghi liên quan |
| `ActionUrl` | `nvarchar(300)` | YES | — | — | Link điều hướng khi nhấn vào thông báo |
| `IsRead` | `bit` | NO | IX | `0` | Đã đọc hay chưa |
| `ReadAt` | `datetime2` | YES | — | — | Thời điểm đọc |
| `CreatedAt` | `datetime2` | NO | IX | `SYSUTCDATETIME()` | Thời điểm tạo |

### 3.14. Bảng `Reviews`
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `int` | NO | PK | `IDENTITY(1,1)` | Khóa chính đánh giá |
| `ShipmentId` | `int` | NO | FK | FK -> `Shipments(Id)` | Chuyến đã hoàn thành |
| `ReviewerUserId` | `nvarchar(450)` | NO | FK | FK -> `AspNetUsers(Id)` | Người đánh giá |
| `RevieweeUserId` | `nvarchar(450)` | NO | FK | FK -> `AspNetUsers(Id)` | Người được đánh giá |
| `Rating` | `tinyint` | NO | — | `CHECK (Rating BETWEEN 1 AND 5)` | Số sao 1–5 |
| `Comment` | `nvarchar(1000)` | YES | — | — | Nhận xét chi tiết |
| `CreatedAt` | `datetime2` | NO | — | `SYSUTCDATETIME()` | Thời điểm đánh giá |

### 3.15. Bảng `Complaints`
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `int` | NO | PK | `IDENTITY(1,1)` | Khóa chính khiếu nại |
| `ShipmentId` | `int` | NO | FK | FK -> `Shipments(Id)` | Chuyến hàng phát sinh sự cố |
| `ReporterUserId` | `nvarchar(450)` | NO | FK | FK -> `AspNetUsers(Id)` | Người gửi khiếu nại |
| `AgainstUserId` | `nvarchar(450)` | YES | FK | FK -> `AspNetUsers(Id)` | Đối tượng bị khiếu nại |
| `Category` | `tinyint` | NO | — | `1..5` | `1=Hư hỏng, 2=Chậm trễ, 3=Thái độ, 4=Thanh toán, 5=Khác` |
| `Title` | `nvarchar(200)` | NO | — | — | Tiêu đề khiếu nại |
| `Description` | `nvarchar(2000)` | NO | — | — | Nội dung mô tả chi tiết |
| `EvidenceImageUrl` | `nvarchar(500)` | YES | — | — | Ảnh bằng chứng kèm theo |
| `Status` | `tinyint` | NO | — | `0` (`Open`) | `0=Open, 1=Investigating, 2=Resolved, 3=Rejected` |
| `ResolutionNote` | `nvarchar(2000)` | YES | — | — | Kết quả xử lý của Admin |
| `ResolvedByAdminId` | `nvarchar(450)` | YES | FK | FK -> `AspNetUsers(Id)` | Admin giải quyết |
| `CreatedAt` | `datetime2` | NO | — | `SYSUTCDATETIME()` | Thời điểm gửi |
| `ResolvedAt` | `datetime2` | YES | — | — | Thời điểm đóng khiếu nại |

### 3.16. Bảng `AdminAuditLogs` *(Đề xuất bổ sung)*
| Cột | Kiểu dữ liệu SQL | Null | Key | Mặc định / Ràng buộc | Mô tả |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `Id` | `int` | NO | PK | `IDENTITY(1,1)` | Khóa chính |
| `AdminUserId` | `nvarchar(450)` | NO | FK | FK -> `AspNetUsers(Id)` | Tài khoản Admin thao tác |
| `Action` | `nvarchar(100)` | NO | — | VD: `VerifyDriver`, `LockVehicle` | Hành động thực hiện |
| `TargetEntity` | `nvarchar(100)` | NO | — | VD: `Driver`, `Vehicle`, `Shipment` | Thực thể bị tác động |
| `TargetEntityId` | `nvarchar(100)` | NO | — | — | ID bản ghi bị tác động |
| `OldValueJson` | `nvarchar(max)` | YES | — | — | Giá trị trước thay đổi (không chứa dữ liệu nhạy cảm) |
| `NewValueJson` | `nvarchar(max)` | YES | — | — | Giá trị sau thay đổi |
| `Reason` | `nvarchar(500)` | YES | — | — | Lý do thực hiện |
| `IpAddress` | `nvarchar(45)` | YES | — | — | Địa chỉ IP nguồn |
| `CreatedAt` | `datetime2` | NO | IX | `SYSUTCDATETIME()` | Thời điểm ghi nhận |

---

## 4. Chuẩn hóa Giá trị Enum (Dùng chung Backend & Database)

- **`VerificationStatus`:** `0 = Pending` (Chờ xác minh), `1 = Verified` (Đã xác minh), `2 = Rejected` (Bị từ chối), `3 = Suspended/Locked` (Bị khóa).
- **`ShipmentStatus` (9 trạng thái):**
  - `0 = Open` (Đang tìm tài xế)
  - `1 = Assigned` (Đã có tài xế)
  - `2 = GoingToPickup` (Tài xế đang đến lấy hàng)
  - `3 = PickedUp` (Đã lấy hàng)
  - `4 = InTransit` (Đang vận chuyển)
  - `5 = Delivered` (Đã giao hàng)
  - `6 = Completed` (Hoàn thành)
  - `7 = Cancelled` (Đã hủy)
  - `8 = Disputed` (Đang khiếu nại)
- **`BookingStatus`:** `1 = Active`, `2 = Completed`, `3 = Cancelled`.

---

## 5. Chiến lược Khóa ngoại, Index & Cơ chế Chống Trùng Lịch sử

### 5.1. Chiến lược `DeleteBehavior` trên SQL Server
SQL Server báo lỗi *"may cause cycles or multiple cascade paths"* nếu một bảng có nhiều đường dẫn `ON DELETE CASCADE` trỏ về cùng một bảng gốc (ví dụ `AspNetUsers` đi qua `Drivers` / `Shippers` rồi tới `Shipments` / `Bookings` / `Reviews`). Do đó:
- Sử dụng `DeleteBehavior.Restrict` (hoặc `NoAction`) làm mặc định cho các khóa ngoại đa đường dẫn (`Shipments`, `Bookings`, `Reviews`, `Complaints`, `VerifiedByUserId`, `ChangedByUserId`, `AdminAuditLogs`).
- Chỉ áp dụng `Cascade` cho quan hệ sở hữu thuần túy 1 nhánh không vòng lặp (ví dụ `Shipments -> ShipmentRequirements`, `AspNetUsers -> Notifications`), hoặc dùng xóa mềm (`IsDeleted = 1`, `IsActive = 0`) cho `Vehicles` và tài khoản người dùng để bảo toàn toàn vẹn lịch sử vận tải.

### 5.2. Các Index Trọng yếu & Ràng buộc Duy nhất
1. **Chống nhận trùng 100% ở tầng SQL Server:**
   ```sql
   CREATE UNIQUE INDEX UX_Bookings_Shipment_Active
   ON Bookings (ShipmentId)
   WHERE Status IN (1, 2);
   ```
   *(Một chuyến hàng có thể có các Booking cũ từng bị `Cancelled` = 3 trước đó nếu quy trình cho phép mở lại hoặc hủy, nhưng tuyệt đối chỉ có tối đa 1 Booking đang `Active` = 1 hoặc `Completed` = 2.)*
2. **Biển số xe duy nhất (hỗ trợ xóa mềm):**
   ```sql
   CREATE UNIQUE INDEX UX_Vehicles_LicensePlate_Active
   ON Vehicles (LicensePlate)
   WHERE IsDeleted = 0;
   ```
3. **Chống đánh giá trùng mỗi chuyến:** `UNIQUE (ShipmentId, ReviewerUserId)` trên bảng `Reviews`.
4. **Tối ưu truy vấn Marketplace:** Composite Index trên `Shipments (Status, PickupProvince, DeliveryProvince, PickupTime)` và `Shipments (Status, CreatedAt DESC)`.
5. **Tối ưu Chuông thông báo:** Index trên `Notifications (UserId, IsRead, CreatedAt DESC)`.

### 5.3. Dữ liệu Khởi tạo Dự kiến (Seed Data ở Giai đoạn 3)
- **Roles (`AspNetRoles`):** `Driver`, `Shipper`, `Admin`.
- **Loại phương tiện (`VehicleTypes`):** `Xe tải`, `Xe đầu kéo`, `Xe container`, `Xe bán tải / Van tải`.
- **Kiểu thùng (`VehicleBodyTypes`):** `Mui bạt`, `Thùng kín`, `Cánh dơi`, `Đông lạnh`, `Xe sàn`, `Thùng ben`, `Thùng lửng`, `Sơ-mi rơ-moóc Container`.
- **Mức tải trọng (`LoadCapacities`):** `1 tấn`, `2 tấn`, `3.5 tấn`, `5 tấn`, `8 tấn`, `10 tấn`, `15 tấn`, `20 tấn`, `30 tấn`.
- **Chính sách bảo mật Seed:** Không khởi tạo tài khoản Admin bằng mật khẩu tĩnh yếu trong mã nguồn hay Migration.
