# Tài liệu Thiết kế Use Case – TruckLink

> **Phiên bản:** 1.0  
> **Mục tiêu:** Xác định đầy đủ các Actor, Use Case, mối quan hệ (Association, Include, Extend, Generalization) và đặc tả các Use Case trọng yếu của hệ thống TruckLink.

---

## 1. Xác định Actor & Quan hệ Kế thừa (Generalization)

Hệ thống TruckLink gồm 4 Actor cụ thể và 1 Actor trừu tượng:

| Actor | Loại | Mô tả vai trò |
| :--- | :--- | :--- |
| **Guest** | Cụ thể | Khách chưa đăng nhập; xem trang giới thiệu, đăng ký Driver/Shipper hoặc đăng nhập. |
| **AuthenticatedUser** | Trừu tượng | Người dùng đã đăng nhập thành công; sở hữu các hành vi dùng chung (đăng xuất, xem thông báo, đổi thông tin cơ bản). |
| **Driver** | Cụ thể (kế thừa `AuthenticatedUser`) | Tài xế xe tải quản lý hồ sơ, đa phương tiện, tìm kiếm và nhận chuyến hàng, cập nhật quá trình vận chuyển. |
| **Shipper** | Cụ thể (kế thừa `AuthenticatedUser`) | Chủ hàng đăng chuyến vận tải, theo dõi hành trình, xem thông tin tài xế được gán, xác nhận hoàn thành và đánh giá. |
| **Admin** | Cụ thể (kế thừa `AuthenticatedUser`) | Quản trị viên kiểm duyệt hồ sơ/phương tiện, quản lý danh mục xe, giám sát chuyến hàng và xử lý khiếu nại. |

### Sơ đồ Kế thừa Actor (Generalization)

```mermaid
flowchart TD
    Guest["Guest (Khách vãng lai)"]
    AuthUser["AuthenticatedUser (Người dùng đã đăng nhập)"]
    Driver["Driver (Tài xế)"]
    Shipper["Shipper (Chủ hàng)"]
    Admin["Admin (Quản trị viên)"]

    Driver -->|"kế thừa (Generalization)"| AuthUser
    Shipper -->|"kế thừa (Generalization)"| AuthUser
    Admin -->|"kế thừa (Generalization)"| AuthUser
```

---

## 2. Sơ đồ Use Case Tổng quan Hệ thống

```mermaid
flowchart LR
    Guest["Guest"]
    Driver["Driver"]
    Shipper["Shipper"]
    Admin["Admin"]

    subgraph TruckLinkSystem["Hệ thống TruckLink"]
        UC_PUB["Nhóm 1: Xem thông tin công khai & Xác thực"]
        UC_DRV["Nhóm 2: Hồ sơ Tài xế & Quản lý Phương tiện"]
        UC_SHP["Nhóm 3: Hồ sơ Chủ hàng & Quản lý Chuyến hàng"]
        UC_MKT["Nhóm 4: Marketplace Tìm kiếm & Nhận chuyến FCFS"]
        UC_TRK["Nhóm 5: Vận chuyển, Thông báo, Đánh giá & Khiếu nại"]
        UC_ADM["Nhóm 6: Quản trị, Kiểm duyệt & Xử lý Tranh chấp"]
    end

    Guest --- UC_PUB
    Driver --- UC_PUB
    Shipper --- UC_PUB
    Admin --- UC_PUB

    Driver --- UC_DRV
    Driver --- UC_MKT
    Driver --- UC_TRK

    Shipper --- UC_SHP
    Shipper --- UC_TRK

    Admin --- UC_ADM
    Admin --- UC_TRK
```

---

## 3. Sơ đồ Use Case Chi tiết theo 6 Phân hệ

### 3.1. Phân hệ 1: Thông tin Công khai & Xác thực Tài khoản

```mermaid
flowchart LR
    Guest["Guest"]
    AuthUser["AuthenticatedUser"]

    subgraph AuthModule["Phân hệ Công khai & Xác thực"]
        UC01(["UC-01: Xem Trang chủ / Giới thiệu / Liên hệ"])
        UC02(["UC-02: Đăng ký tài khoản Driver"])
        UC03(["UC-03: Đăng ký tài khoản Shipper"])
        UC04(["UC-04: Kiểm tra hợp lệ dữ liệu & Email trùng"])
        UC05(["UC-05: Đăng nhập hệ thống"])
        UC06(["UC-06: Ghi nhớ đăng nhập (Remember Me)"])
        UC07(["UC-07: Đăng xuất"])
        UC08(["UC-08: Điều hướng Dashboard theo Role"])
    end

    Guest --- UC01
    Guest --- UC02
    Guest --- UC03
    Guest --- UC05
    AuthUser --- UC07

    UC02 -.->|"«include»"| UC04
    UC03 -.->|"«include»"| UC04
    UC05 -.->|"«include»"| UC08
    UC06 -.->|"«extend»"| UC05
```

### 3.2. Phân hệ 2: Quản lý Hồ sơ Tài xế & Phương tiện

```mermaid
flowchart LR
    Driver["Driver"]

    subgraph DriverModule["Phân hệ Tài xế & Phương tiện"]
        UC09(["UC-09: Xem Dashboard Tài xế"])
        UC10(["UC-10: Xem & Cập nhật Hồ sơ Tài xế"])
        UC11(["UC-11: Tải lên Giấy tờ Xác minh (CCCD, GPLX)"])
        UC12(["UC-12: Đăng ký Phương tiện mới"])
        UC13(["UC-13: Tải lên Đăng ký xe & Đăng kiểm"])
        UC14(["UC-14: Xem, Sửa, Xóa Phương tiện sở hữu"])
        UC15(["UC-15: Kiểm tra Quyền sở hữu & Chuyển trạng thái Chờ duyệt"])
    end

    Driver --- UC09
    Driver --- UC10
    Driver --- UC11
    Driver --- UC12
    Driver --- UC14

    UC12 -.->|"«include»"| UC13
    UC14 -.->|"«include»"| UC15
```

### 3.3. Phân hệ 3: Quản lý Hồ sơ Chủ hàng & Đăng chuyến

```mermaid
flowchart LR
    Shipper["Shipper"]

    subgraph ShipperModule["Phân hệ Chủ hàng & Đăng chuyến"]
        UC16(["UC-16: Xem Dashboard Chủ hàng"])
        UC17(["UC-17: Xem & Cập nhật Hồ sơ Chủ hàng"])
        UC18(["UC-18: Đăng chuyến hàng mới"])
        UC19(["UC-19: Tải ảnh Hàng hóa"])
        UC20(["UC-20: Xem danh sách & Lọc chuyến đã đăng"])
        UC21(["UC-21: Sửa thông tin chuyến (khi Open)"])
        UC22(["UC-22: Hủy chuyến hàng"])
        UC23(["UC-23: Xem Thông tin Tài xế được gán"])
        UC24(["UC-24: Kiểm tra Trạng thái & Quyền sở hữu Chuyến"])
    end

    Shipper --- UC16
    Shipper --- UC17
    Shipper --- UC18
    Shipper --- UC20
    Shipper --- UC21
    Shipper --- UC22
    Shipper --- UC23

    UC19 -.->|"«extend»"| UC18
    UC21 -.->|"«include»"| UC24
    UC22 -.->|"«include»"| UC24
    UC23 -.->|"«include»"| UC24
```

### 3.4. Phân hệ 4: Marketplace Tìm kiếm & Nhận chuyến (FCFS)

```mermaid
flowchart LR
    Driver["Driver"]
    Shipper["Shipper (Nhận thông báo)"]

    subgraph MarketplaceModule["Phân hệ Marketplace & Đặt chuyến FCFS"]
        UC25(["UC-25: Xem danh sách chuyến Open"])
        UC26(["UC-26: Lọc & Tìm kiếm chuyến đa tiêu chí"])
        UC27(["UC-27: Lọc chuyến phù hợp Phương tiện của tôi"])
        UC28(["UC-28: Xem Chi tiết Chuyến hàng"])
        UC29(["UC-29: Nhận chuyến hàng (FCFS)"])
        UC30(["UC-30: Kiểm tra Xác minh & Matching Xe tại Backend"])
        UC31(["UC-31: Khóa giao dịch & Chống nhận trùng (RowVersion)"])
        UC32(["UC-32: Gửi Thông báo Realtime cho Chủ hàng"])
    end

    Driver --- UC25
    Driver --- UC28
    Driver --- UC29

    UC26 -.->|"«extend»"| UC25
    UC27 -.->|"«extend»"| UC25
    UC29 -.->|"«include»"| UC30
    UC29 -.->|"«include»"| UC31
    UC29 -.->|"«include»"| UC32
    UC32 --- Shipper
```

### 3.5. Phân hệ 5: Vận chuyển, Thông báo, Đánh giá & Khiếu nại

```mermaid
flowchart LR
    Driver["Driver"]
    Shipper["Shipper"]
    AuthUser["AuthenticatedUser"]

    subgraph TrackingModule["Phân hệ Theo dõi Vận chuyển & Tương tác"]
        UC33(["UC-33: Cập nhật Trạng thái Vận chuyển"])
        UC34(["UC-34: Tải ảnh Xác nhận Lấy/Giao hàng"])
        UC35(["UC-35: Ghi nhận Lịch sử Trạng thái"])
        UC36(["UC-36: Theo dõi Hành trình & Lịch sử Chuyến"])
        UC37(["UC-37: Chủ hàng Xác nhận Hoàn thành"])
        UC38(["UC-38: Đánh giá Tài xế sau Hoàn thành"])
        UC39(["UC-39: Báo cáo Sự cố / Gửi Khiếu nại"])
        UC40(["UC-40: Xem & Đánh dấu đã đọc Thông báo Realtime"])
    end

    Driver --- UC33
    Driver --- UC36
    Driver --- UC39
    Shipper --- UC36
    Shipper --- UC37
    Shipper --- UC38
    Shipper --- UC39
    AuthUser --- UC40

    UC33 -.->|"«include»"| UC35
    UC34 -.->|"«extend»"| UC33
    UC37 -.->|"«include»"| UC35
    UC38 -.->|"«extend»"| UC37
```

### 3.6. Phân hệ 6: Quản trị Hệ thống (Admin)

```mermaid
flowchart LR
    Admin["Admin"]

    subgraph AdminModule["Phân hệ Quản trị Admin"]
        UC41(["UC-41: Xem Dashboard Thống kê & Biểu đồ"])
        UC42(["UC-42: Kiểm duyệt Tài xế & Giấy tờ"])
        UC43(["UC-43: Quản lý & Kiểm duyệt Chủ hàng"])
        UC44(["UC-44: Kiểm duyệt Phương tiện"])
        UC45(["UC-45: Khóa / Mở khóa Tài khoản hoặc Xe"])
        UC46(["UC-46: Quản lý Danh mục Loại xe, Thùng, Tải trọng"])
        UC47(["UC-47: Giám sát & Hủy/Khóa Chuyến hàng"])
        UC48(["UC-48: Xử lý Khiếu nại & Tranh chấp"])
        UC49(["UC-49: Ghi Nhật ký Kiểm toán (Audit Log)"])
    end

    Admin --- UC41
    Admin --- UC42
    Admin --- UC43
    Admin --- UC44
    Admin --- UC45
    Admin --- UC46
    Admin --- UC47
    Admin --- UC48

    UC42 -.->|"«include»"| UC49
    UC44 -.->|"«include»"| UC49
    UC45 -.->|"«include»"| UC49
    UC47 -.->|"«include»"| UC49
    UC48 -.->|"«include»"| UC49
```

---

## 4. Bảng Tổng hợp Mối quan hệ giữa các Use Case

| Loại quan hệ | Nguồn | Đích | Ý nghĩa nghiệp vụ |
| :--- | :--- | :--- | :--- |
| **Generalization** | `Driver`, `Shipper`, `Admin` | `AuthenticatedUser` | Cả 3 vai trò kế thừa quyền đăng xuất và quản lý thông báo chung. |
| **Association** | `Guest`, `Driver`, `Shipper`, `Admin` | Các UC tương ứng phân hệ | Liên kết trực tiếp tác nhân được phép kích hoạt Use Case. |
| **Include** | `UC-02`, `UC-03` | `UC-04` | Mọi đăng ký tài khoản bắt buộc kiểm tra hợp lệ dữ liệu & trùng Email. |
| **Include** | `UC-05` | `UC-08` | Đăng nhập thành công luôn kiểm tra Role để chuyển hướng Dashboard phù hợp. |
| **Include** | `UC-12` | `UC-13` | Đăng ký phương tiện luôn bao gồm tải giấy đăng ký và đăng kiểm. |
| **Include** | `UC-14` | `UC-15` | Sửa/xóa phương tiện luôn kiểm tra quyền sở hữu tại Backend. |
| **Include** | `UC-21`, `UC-22`, `UC-23` | `UC-24` | Mọi thao tác trên chuyến của Shipper đều phải kiểm tra chủ sở hữu & trạng thái hợp lệ. |
| **Include** | `UC-29` | `UC-30`, `UC-31`, `UC-32` | Nhận chuyến luôn kiểm tra điều kiện xác minh/matching, khóa giao dịch FCFS và gửi thông báo Shipper. |
| **Include** | `UC-33`, `UC-37` | `UC-35` | Mọi thay đổi trạng thái chuyến bắt buộc ghi lịch sử `ShipmentStatusHistories`. |
| **Include** | `UC-42`, `UC-44`, `UC-45`, `UC-47`, `UC-48` | `UC-49` | Các thao tác kiểm duyệt, khóa, hủy, xử lý khiếu nại của Admin bắt buộc ghi Audit Log. |
| **Extend** | `UC-06` | `UC-05` | Tùy chọn "Ghi nhớ đăng nhập" mở rộng hành vi đăng nhập khi người dùng tick chọn. |
| **Extend** | `UC-19` | `UC-18` | Tải ảnh hàng hóa là mở rộng tùy chọn khi chủ hàng đăng chuyến. |
| **Extend** | `UC-26`, `UC-27` | `UC-25` | Lọc theo tiêu chí và lọc theo xe phù hợp mở rộng màn hình danh sách chuyến Marketplace. |
| **Extend** | `UC-34` | `UC-33` | Tải ảnh xác nhận mở rộng bước cập nhật trạng thái (bắt buộc khi báo `Delivered`). |
| **Extend** | `UC-38` | `UC-37` | Sau khi xác nhận hoàn thành chuyến, chủ hàng có thể thực hiện đánh giá tài xế. |

---

## 5. Đặc tả Chi tiết Các Use Case Trọng yếu

### UC-02 / UC-03: Đăng ký Tài khoản (Driver / Shipper)
- **Actor chính:** Guest.
- **Tiền điều kiện:** Người dùng chưa đăng nhập hoặc truy cập trang Đăng ký công khai.
- **Luồng chính:**
  1. Người dùng chọn loại tài khoản (`Tài xế` hoặc `Chủ hàng`).
  2. Hệ thống hiển thị form tương ứng (Driver: Họ tên, SĐT, Email, Mật khẩu, Xác nhận mật khẩu; Shipper: bổ sung Địa chỉ và Tên cá nhân/Doanh nghiệp).
  3. Người dùng điền thông tin và gửi form (`POST` có CSRF token).
  4. Hệ thống kiểm tra Validation, kiểm tra Email chưa tồn tại, tạo `ApplicationUser` qua `UserManager` (mật khẩu được hash), gán Role `Driver` hoặc `Shipper`, tạo hồ sơ `Drivers`/`Shippers` ở trạng thái `Pending`.
  5. Hệ thống thông báo đăng ký thành công và điều hướng đăng nhập (hoặc tự động đăng nhập tới Dashboard tương ứng).
- **Luồng ngoại lệ:** Email đã tồn tại / mật khẩu yếu / thiếu trường bắt buộc → giữ nguyên dữ liệu hợp lệ trên form và hiển thị thông báo lỗi cụ thể.
- **Hậu điều kiện:** Tài khoản mới được lưu vào SQL Server với Role tương ứng; tuyệt đối không thể chọn Role `Admin`.

### UC-12: Đăng ký Phương tiện
- **Actor chính:** Driver.
- **Tiền điều kiện:** Driver đã đăng nhập với Role `Driver`.
- **Luồng chính:**
  1. Driver mở chức năng "Thêm phương tiện".
  2. Nhập biển số xe, chọn độc lập Loại xe, Mức tải trọng (+ nhập tải trọng thực tế), Kiểu thùng xe, kích thước thùng (D×R×C), thể tích, kích thước Container (20ft/40ft nếu là xe đầu kéo/container).
  3. Tải lên ảnh phương tiện, giấy đăng ký xe, giấy đăng kiểm và ngày hết hạn đăng kiểm.
  4. Hệ thống kiểm tra định dạng/dung lượng tệp, kiểm tra biển số xe chưa trùng trong hệ thống.
  5. Hệ thống lưu bản ghi `Vehicles` với `VerificationStatus = Pending` và các bản ghi `DriverDocuments`.
- **Luồng ngoại lệ:** Biển số trùng / tệp vượt kích thước hoặc sai định dạng → báo lỗi và không lưu bản ghi.
- **Hậu điều kiện:** Phương tiện mới xuất hiện trong danh sách xe của Driver ở trạng thái `Chờ xác minh`, chưa được phép dùng để nhận chuyến.

### UC-18: Đăng chuyến hàng mới
- **Actor chính:** Shipper.
- **Tiền điều kiện:** Shipper đã đăng nhập và tài khoản đang hoạt động (`IsActive = true`).
- **Luồng chính:**
  1. Shipper mở form "Đăng chuyến hàng".
  2. Nhập nhóm thông tin hàng hóa, nhóm thông tin vận chuyển (tỉnh/địa chỉ lấy & giao, thời gian lấy < thời gian giao dự kiến, giá cước > 0), nhóm yêu cầu phương tiện (loại xe, tải trọng tối thiểu, kiểu thùng, kích thước/container nếu có) và tải ảnh hàng hóa (nếu có).
  3. Hệ thống validate toàn bộ dữ liệu và sinh mã chuyến `ShipmentCode` duy nhất.
  4. Hệ thống lưu `Shipments` (`Status = Open`), `ShipmentRequirements`, và bản ghi đầu tiên trong `ShipmentStatusHistories`.
  5. Kích hoạt gửi thông báo SignalR cho các tài xế có xe đã duyệt phù hợp (ở Giai đoạn 11).
- **Luồng ngoại lệ:** Thiếu trường bắt buộc, giá cước ≤ 0, thời gian giao trước thời gian lấy → báo lỗi chi tiết tại từng trường.
- **Hậu điều kiện:** Chuyến hàng xuất hiện trên Marketplace ở trạng thái `Open`.

### UC-26 / UC-27: Tìm kiếm & Lọc Chuyến hàng trên Marketplace
- **Actor chính:** Driver.
- **Tiền điều kiện:** Driver đã đăng nhập.
- **Luồng chính:**
  1. Driver truy cập Marketplace; mặc định hiển thị các chuyến `Status = Open` có phân trang.
  2. Driver chọn bộ lọc: Tỉnh/Thành đi, Tỉnh/Thành đến, tải trọng, kiểu thùng, loại xe, khoảng giá, ngày lấy hàng, loại hàng hoặc bật chế độ "Chỉ hiện chuyến phù hợp với xe của tôi".
  3. Backend xây dựng truy vấn LINQ (kết hợp kiểm tra khớp yêu cầu xe nếu bật lọc theo xe), sắp xếp theo giá cước hoặc ngày đăng, phân trang phía máy chủ.
  4. Trả kết quả về Razor View; nếu không có chuyến nào phù hợp thì hiển thị Empty State kèm nút xóa bộ lọc.
- **Hậu điều kiện:** Driver xem được danh sách chính xác, không tải thừa toàn bộ dữ liệu DB.

### UC-29: Nhận chuyến hàng (FCFS)
- **Actor chính:** Driver.
- **Tiền điều kiện:** Driver có `VerificationStatus == Verified`, không bị khóa, và sở hữu ít nhất 1 phương tiện `Verified` phù hợp với chuyến đang `Open`.
- **Luồng chính:**
  1. Driver chọn phương tiện hợp lệ và nhấn "Nhận chuyến" tại trang chi tiết chuyến.
  2. Backend mở Database Transaction (Isolation Level phù hợp).
  3. Kiểm tra lại toàn bộ điều kiện: Driver đã duyệt & active, Vehicle thuộc Driver & đã duyệt & sẵn sàng, Shipment còn `Open`, thông số Vehicle khớp `ShipmentRequirements`.
  4. Cập nhật `Shipments` (`Status = Assigned`, `AssignedDriverId`, `AssignedVehicleId`, `AssignedAt`) dựa trên `RowVersion`, tạo `Bookings` (`Status = Active`), tạo `ShipmentStatusHistories`.
  5. Commit Transaction, gửi thông báo cho Shipper (lưu `Notifications` + đẩy SignalR).
- **Luồng ngoại lệ:**
  - Chuyến vừa được tài xế khác nhận trước (`DbUpdateConcurrencyException` hoặc vi phạm `UX_Bookings_Shipment_Active`) → Rollback và thông báo "Rất tiếc, chuyến hàng này đã có tài xế nhận".
  - Tài xế chưa duyệt / xe không phù hợp / chuyến đã hủy → trả thông báo lỗi nghiệp vụ rõ ràng.
- **Hậu điều kiện:** Chỉ duy nhất 1 `Booking` hiệu lực được tạo cho chuyến hàng.

### UC-23: Chủ hàng Xem Thông tin Tài xế
- **Actor chính:** Shipper.
- **Tiền điều kiện:** Shipper đã đăng nhập và là chủ sở hữu chuyến hàng.
- **Luồng chính:**
  1. Shipper mở trang Chi tiết chuyến hàng của mình.
  2. Backend kiểm tra `Shipment.ShipperId == currentShipper.Id`.
  3. Nếu `Shipment.Status == Open` hoặc `Cancelled` (chưa từng có tài xế nhận) → không trả về SĐT/thông tin tài xế.
  4. Nếu chuyến đã có tài xế nhận (`Assigned` trở đi) → trả về Họ tên, Ảnh đại diện, SĐT, Biển số xe, Loại xe, Tải trọng, Kiểu thùng và Trạng thái xác minh.
- **Luồng ngoại lệ:** Shipper khác truy cập URL chi tiết chuyến không thuộc quyền sở hữu → Backend trả HTTP `403 Forbidden` hoặc `404 Not Found`.

### UC-33 / UC-37: Cập nhật Quá trình Vận chuyển & Xác nhận Hoàn thành
- **Actor chính:** Driver (các bước vận chuyển), Shipper (xác nhận hoàn thành).
- **Tiền điều kiện:** Chuyến đang ở trạng thái `Assigned` trở đi.
- **Luồng chính:**
  1. Driver mở chuyến đang thực hiện và thực hiện chuyển bước tuần tự: `Assigned` → `GoingToPickup` → `PickedUp` → `InTransit` → `Delivered`.
  2. Tại bước `Delivered`, Driver tải ảnh minh chứng giao hàng và ghi chú bàn giao.
  3. Backend kiểm tra đúng tài xế được gán, kiểm tra ma trận chuyển trạng thái hợp lệ, cập nhật `Shipments.Status`, ghi `ShipmentStatusHistories` và thông báo cho Shipper.
  4. Shipper kiểm tra ảnh minh chứng và nhấn "Xác nhận hoàn thành" (`Delivered` → `Completed`), cập nhật `Bookings.Status = Completed` và tăng `Drivers.CompletedTripsCount`.
- **Luồng ngoại lệ:** Gọi API nhảy cóc trạng thái (ví dụ `Assigned` → `Delivered`) hoặc người dùng khác gọi → Backend từ chối thao tác.

### UC-42 / UC-44: Admin Kiểm duyệt Tài khoản Tài xế & Phương tiện
- **Actor chính:** Admin.
- **Tiền điều kiện:** Đăng nhập với Role `Admin`.
- **Luồng chính:**
  1. Admin mở danh sách hồ sơ tài xế hoặc phương tiện ở trạng thái `Pending`.
  2. Xem chi tiết thông tin khai báo và các tài liệu đính kèm (CCCD, GPLX, Đăng ký xe, Đăng kiểm) qua endpoint kiểm tra quyền.
  3. Admin chọn **Duyệt (`Verified`)** hoặc **Từ chối (`Rejected` + bắt buộc nhập lý do)** hoặc **Khóa (`Locked`/`Suspended`)**.
  4. Backend cập nhật trạng thái, lưu `VerifiedAt` & `VerifiedByUserId`, ghi `AdminAuditLogs` và gửi thông báo cho tài xế.
- **Hậu điều kiện:** Tài xế / phương tiện được duyệt có thể tham gia nhận chuyến; mọi quyết định đều được lưu vết kiểm toán.
