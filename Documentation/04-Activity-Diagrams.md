# Tài liệu Thiết kế Sơ đồ Hoạt động (Activity Diagrams) – TruckLink

> **Phiên bản:** 1.0  
> **Phạm vi:** 8 quy trình nghiệp vụ cốt lõi của hệ thống TruckLink được biểu diễn theo luồng phân vai (Swimlane).

---

## 1. Quy trình 1: Đăng ký Tài khoản Tài xế

- **Mục đích:** Tạo tài khoản người dùng với Role `Driver`, băm mật khẩu an toàn và khởi tạo hồ sơ tài xế ở trạng thái chờ xác minh.
- **Tác nhân:** Khách chưa đăng nhập (Driver tương lai), Hệ thống Backend (Identity & MVC), Cơ sở dữ liệu SQL Server.

```mermaid
flowchart TD
    subgraph S1["Khách (Tài xế)"]
        A1(["Bắt đầu"]) --> A2["Truy cập trang Đăng ký & chọn Tài xế"]
        A2 --> A3["Nhập Họ tên, SĐT, Email, Mật khẩu, Xác nhận mật khẩu"]
        A3 --> A4["Nhấn nút Đăng ký (kèm AntiForgeryToken)"]
        A9["Xem thông báo lỗi & chỉnh sửa lại thông tin"] --> A3
    end

    subgraph S2["Backend ASP.NET Core MVC & Identity"]
        A4 --> B1{"Kiểm tra ModelState & AntiForgery hợp lệ?"}
        B1 -->|"Không"| A9
        B1 -->|"Có"| B2{"Email đã tồn tại trong AspNetUsers?"}
        B2 -->|"Có"| A9
        B2 -->|"Không"| B3["Bắt đầu Transaction CSDL"]
        B3 --> B4["Gọi UserManager.CreateAsync (Hash mật khẩu)"]
        B4 --> B5{"Tạo User thành công?"}
        B5 -->|"Không (Mật khẩu yếu...)"| B6["Rollback & trả lỗi chi tiết"]
        B6 --> A9
        B5 -->|"Có"| B7["Gán Role 'Driver' (không bao giờ gán Admin)"]
        B7 --> B8["Tạo bản ghi Drivers (VerificationStatus = Pending)"]
        B8 --> B9["Commit Transaction"]
        B9 --> B10["Hiển thị thông báo thành công & chuyển trang Đăng nhập / Dashboard"]
    end

    B10 --> Z(["Kết thúc"])
```

- **Luồng ngoại lệ:**
  - Nếu người dùng cố tình sửa payload HTTP để gửi Role `Admin`, Backend bỏ qua hoàn toàn tham số Role từ client và chỉ gán cố định Role `Driver`.
  - Nếu bước tạo bản ghi `Drivers` lỗi, Transaction rollback để không sinh tài khoản mồ côi thiếu hồ sơ.

---

## 2. Quy trình 2: Đăng ký Phương tiện

- **Mục đích:** Cho phép tài xế đăng ký một hoặc nhiều phương tiện với đầy đủ thông số tách biệt (loại xe, tải trọng, kiểu thùng, container 20ft/40ft) và giấy tờ pháp lý.
- **Tác nhân:** Tài xế (`Driver`), Backend MVC, Hệ thống lưu trữ tệp & SQL Server.

```mermaid
flowchart TD
    subgraph S1["Tài xế (Driver)"]
        A1(["Bắt đầu"]) --> A2["Mở mục Quản lý Xe -> Thêm phương tiện"]
        A2 --> A3["Nhập Biển số, chọn Loại xe, Tải trọng, Kiểu thùng, Kích thước, Container 20ft/40ft"]
        A3 --> A4["Tải lên Ảnh xe, Giấy đăng ký xe, Giấy đăng kiểm & Ngày hết hạn"]
        A4 --> A5["Nhấn Lưu phương tiện"]
        A8["Nhận thông báo lỗi & sửa dữ liệu"] --> A3
    end

    subgraph S2["Backend MVC"]
        A5 --> B1{"Xác thực Role Driver & ModelState?"}
        B1 -->|"Không hợp lệ"| A8
        B1 -->|"Hợp lệ"| B2{"Biển số xe đã tồn tại (chưa xóa)?"}
        B2 -->|"Trùng biển số"| A8
        B2 -->|"Chưa trùng"| B3{"Kiểm tra định dạng & dung lượng tệp tải lên?"}
        B3 -->|"Sai định dạng / >5MB"| A8
        B3 -->|"Hợp lệ"| B4["Lưu ảnh xe vào wwwroot/uploads; lưu giấy đăng ký/đăng kiểm vào App_Data/private-docs"]
        B4 --> B5["Lưu Vehicles (VerificationStatus = Pending) & DriverDocuments vào SQL Server"]
        B5 --> B6["Thông báo 'Đã gửi hồ sơ phương tiện chờ Admin duyệt'"]
    end

    B6 --> Z(["Kết thúc"])
```

- **Luồng ngoại lệ:** Nếu xảy ra lỗi ghi SQL Server sau khi đã ghi tệp ra đĩa, dịch vụ lưu trữ xóa tệp rác vừa tạo để đảm bảo nhất quán dữ liệu.

---

## 3. Quy trình 3: Chủ hàng Đăng chuyến

- **Mục đích:** Cho phép chủ hàng tạo chuyến vận chuyển với 3 nhóm thông tin (Hàng hóa, Vận chuyển, Yêu cầu phương tiện) đưa lên Marketplace.
- **Tác nhân:** Chủ hàng (`Shipper`), Backend MVC, SQL Server & SignalR.

```mermaid
flowchart TD
    subgraph S1["Chủ hàng (Shipper)"]
        A1(["Bắt đầu"]) --> A2["Mở chức năng Đăng chuyến hàng"]
        A2 --> A3["Nhập Thông tin hàng hóa (tên, loại, khối lượng, kích thước, ảnh)"]
        A3 --> A4["Nhập Vận chuyển (Tỉnh/địa chỉ lấy-giao, thời gian, giá cước đề xuất)"]
        A4 --> A5["Chọn Yêu cầu phương tiện (Loại xe, Tải trọng min, Kiểu thùng, Container)"]
        A5 --> A6["Nhấn Đăng chuyến"]
        A9["Xem lỗi chi tiết & chỉnh sửa form"] --> A3
    end

    subgraph S2["Backend MVC & SignalR"]
        A6 --> B1{"Role Shipper & Tài khoản IsActive = true?"}
        B1 -->|"Bị khóa"| B2["Từ chối & thông báo liên hệ Admin"]
        B1 -->|"Hợp lệ"| B3{"Kiểm tra Validation (Giá > 0, Giao sau Lấy, Tỉnh hợp lệ)?"}
        B3 -->|"Lỗi"| A9
        B3 -->|"Hợp lệ"| B4["Sinh ShipmentCode duy nhất & lưu ảnh hàng hóa (nếu có)"]
        B4 --> B5["Lưu Shipments (Status = Open), ShipmentRequirements & ShipmentStatusHistories"]
        B5 --> B6["Tìm các Tài xế đã duyệt có xe phù hợp yêu cầu"]
        B6 --> B7["Lưu Notifications & đẩy SignalR thông báo chuyến mới phù hợp"]
        B7 --> B8["Chuyển về Chi tiết chuyến của Chủ hàng"]
    end

    B2 --> Z(["Kết thúc"])
    B8 --> Z
```

---

## 4. Quy trình 4: Tài xế Tìm kiếm Chuyến hàng

- **Mục đích:** Giúp tài xế lọc chính xác các chuyến `Open` trên Marketplace, đặc biệt đảm bảo lọc tương thích phương tiện được kiểm tra ở Backend.
- **Tác nhân:** Tài xế (`Driver`), Backend MVC & SQL Server.

```mermaid
flowchart TD
    subgraph S1["Tài xế (Driver)"]
        A1(["Bắt đầu"]) --> A2["Truy cập Marketplace Chuyến hàng"]
        A2 --> A3["Chọn bộ lọc (Tỉnh đi/đến, Tải trọng, Kiểu thùng, Loại xe, Giá, Ngày, Phù hợp xe tôi)"]
        A3 --> A4["Chọn kiểu sắp xếp (Giá / Ngày đăng) & số trang"]
    end

    subgraph S2["Backend MVC & SQL Server"]
        A4 --> B1["Truy vấn danh sách xe Verified thuộc Driver hiện tại"]
        B1 --> B2["Xây dựng câu truy vấn EF Core trên Shipments WHERE Status = Open"]
        B2 --> B3{"Bật chế độ 'Phù hợp xe của tôi'?"}
        B3 -->|"Có"| B4{"Driver có ít nhất 1 xe Verified?"}
        B4 -->|"Không"| B5["Trả về danh sách rỗng kèm gợi ý hoàn tất xác minh xe"]
        B4 -->|"Có"| B6["Áp dụng điều kiện Matching Backend (Loại xe, Kiểu thùng, Tải trọng, Kích thước, Container)"]
        B3 -->|"Không"| B7["Áp dụng các bộ lọc tiêu chí người dùng đã chọn"]
        B6 --> B8["Áp dụng OrderBy, CountAsync & Skip/Take phân trang (.AsNoTracking)"]
        B7 --> B8
        B8 --> B9{"Có kết quả?"}
        B9 -->|"Có"| B10["Render thẻ chuyến hàng & thanh phân trang"]
        B9 -->|"Không"| B11["Render Empty State & nút Đặt lại bộ lọc"]
    end

    B5 --> Z(["Kết thúc"])
    B10 --> Z
    B11 --> Z
```

---

## 5. Quy trình 5: Tài xế Nhận chuyến (FCFS & Chống nhận trùng)

- **Mục đích:** Đảm bảo cơ chế First-Come, First-Served công bằng, ngăn chặn tuyệt đối 2 tài xế cùng nhận thành công 1 chuyến khi thao tác đồng thời.
- **Tác nhân:** Tài xế (`Driver`), Backend Service, SQL Server (Transaction + RowVersion), SignalR.

```mermaid
flowchart TD
    subgraph S1["Tài xế (Driver)"]
        A1(["Bắt đầu"]) --> A2["Xem chi tiết chuyến & chọn Phương tiện sử dụng"]
        A2 --> A3["Nhấn nút Nhận chuyến (POST + AntiForgery + RowVersion)"]
    end

    subgraph S2["Backend Booking Service & SQL Server"]
        A3 --> B1{"Driver đã Verified & IsActive?"}
        B1 -->|"Không"| E1["Trả lỗi: Tài khoản chưa xác minh hoặc bị khóa"]
        B1 -->|"Có"| B2{"Xe thuộc Driver, Verified & IsAvailable?"}
        B2 -->|"Không"| E2["Trả lỗi: Phương tiện không hợp lệ"]
        B2 -->|"Có"| B3["Mở Database Transaction (ReadCommitted / Serializable)"]
        B3 --> B4["Đọc Shipment kèm ShipmentRequirement"]
        B4 --> B5{"Shipment.Status == Open?"}
        B5 -->|"Không (Assigned/Cancelled)"| E3["Rollback & báo: Chuyến đã có người nhận hoặc đã hủy"]
        B5 -->|"Có"| B6{"Xe thỏa mãn toàn bộ ShipmentRequirement?"}
        B6 -->|"Không"| E4["Rollback & báo: Phương tiện không đáp ứng yêu cầu chuyến"]
        B6 -->|"Có"| B7["Gán AssignedDriverId, AssignedVehicleId, Status = Assigned, AssignedAt"]
        B7 --> B8["Thêm Booking (Active) & ShipmentStatusHistory"]
        B8 --> B9["SaveChangesAsync (Kiểm tra RowVersion & UX_Bookings_Shipment_Active)"]
        B9 --> B10{"Xảy ra DbUpdateConcurrencyException hoặc Unique Key Violation?"}
        B10 -->|"Có (Tài xế khác vừa nhận trước)"| E5["Rollback & báo: Chuyến vừa được tài xế khác nhận trước đó"]
        B10 -->|"Không"| B11["Commit Transaction"]
        B11 --> B12["Lưu Notification & đẩy SignalR tới Shipper"]
        B12 --> B13["Chuyển hướng tới Chi tiết Chuyến đang thực hiện"]
    end

    E1 --> Z(["Kết thúc"])
    E2 --> Z
    E3 --> Z
    E4 --> Z
    E5 --> Z
    B13 --> Z
```

---

## 6. Quy trình 6: Chủ hàng Xem Thông tin Tài xế

- **Mục đích:** Bảo mật thông tin cá nhân và SĐT tài xế, chỉ cho phép chủ hàng sở hữu chuyến xem sau khi chuyến được nhận thành công.
- **Tác nhân:** Chủ hàng (`Shipper`), Backend MVC.

```mermaid
flowchart TD
    subgraph S1["Chủ hàng (Shipper)"]
        A1(["Bắt đầu"]) --> A2["Mở chi tiết một chuyến hàng đã đăng"]
    end

    subgraph S2["Backend MVC"]
        A2 --> B1{"Chủ hàng hiện tại là Shipper sở hữu chuyến?"}
        B1 -->|"Không"| B2["Trả về HTTP 403 Forbidden / Chuyển trang Lỗi truy cập"]
        B1 -->|"Có"| B3{"Trạng thái chuyến >= Assigned và có AssignedDriverId?"}
        B3 -->|"Chưa (Open hoặc Cancelled trước khi nhận)"| B4["Ẩn khối liên hệ tài xế; hiển thị 'Đang chờ tài xế nhận chuyến'"]
        B3 -->|"Đã nhận"| B5["Truy vấn Driver (Họ tên, Ảnh, SĐT, Trạng thái xác minh) & Vehicle (Biển số, Loại, Tải trọng)"]
        B5 --> B6["Render thẻ Thông tin Tài xế & Nút Gọi điện cho Chủ hàng"]
    end

    B2 --> Z(["Kết thúc"])
    B4 --> Z
    B6 --> Z
```

---

## 7. Quy trình 7: Quản lý Quá trình Vận chuyển (9 Trạng thái)

- **Mục đích:** Điều phối và ghi vết đầy đủ mọi chuyển đổi trạng thái từ lúc nhận chuyến đến khi hoàn tất hoặc giải quyết tranh chấp.
- **Tác nhân:** Tài xế (`Driver`), Chủ hàng (`Shipper`), Quản trị viên (`Admin`), Backend & SignalR.

```mermaid
flowchart TD
    A1(["Chuyến đang ở trạng thái Assigned"]) --> D1["Driver: Xác nhận Đang đến lấy hàng (GoingToPickup)"]
    D1 --> D2["Driver: Xác nhận Đã lấy hàng (PickedUp) + ảnh/ghi chú"]
    D2 --> D3["Driver: Chuyển sang Đang vận chuyển (InTransit)"]
    D3 --> Q1{"Phát sinh sự cố / Khiếu nại?"}
    Q1 -->|"Có (Driver hoặc Shipper báo)"| DIS["Chuyển sang Disputed + tạo bản ghi Complaints"]
    DIS --> ADM["Admin: Kiểm tra lịch sử, bằng chứng & xử lý"]
    ADM --> END_DIS(["Admin chốt: Completed hoặc Cancelled + AuditLog"])

    Q1 -->|"Không"| D4["Driver: Xác nhận Đã giao hàng (Delivered) + Tải ảnh bàn giao"]
    D4 --> Q2{"Shipper kiểm tra hàng & ảnh?"}
    Q2 -->|"Khiếu nại thiếu/hư hỏng"| DIS
    Q2 -->|"Đồng ý nghiệm thu"| S1["Shipper: Nhấn Xác nhận Hoàn thành (Completed)"]
    S1 --> S2["Backend: Cập nhật Booking = Completed, tăng CompletedTripsCount, mở quyền Đánh giá"]
    S2 --> Z(["Kết thúc"])
    END_DIS --> Z
```

> **Lưu ý kiểm soát:** Mỗi mũi tên chuyển trạng thái trong sơ đồ trên khi thực thi ở Backend đều phải kiểm tra hợp lệ theo ma trận `BR-09`, lưu một bản ghi mới vào `ShipmentStatusHistories` và gửi thông báo SignalR cho bên liên quan.

---

## 8. Quy trình 8: Admin Kiểm duyệt Tài khoản & Phương tiện

- **Mục đích:** Đảm bảo chỉ tài xế và phương tiện đủ điều kiện pháp lý mới được hoạt động nhận chuyến trên sàn TruckLink.
- **Tác nhân:** Quản trị viên (`Admin`), Backend Admin Portal, SQL Server & SignalR.

```mermaid
flowchart TD
    subgraph S1["Quản trị viên (Admin)"]
        A1(["Bắt đầu"]) --> A2["Mở danh sách Tài xế / Phương tiện chờ xác minh"]
        A2 --> A3["Chọn hồ sơ cần duyệt -> Xem chi tiết & mở ảnh CCCD/GPLX/Đăng kiểm"]
        A3 --> A4{"Đánh giá tính hợp lệ hồ sơ?"}
        A4 -->|"Đạt yêu cầu"| A5["Chọn Duyệt (Verified)"]
        A4 -->|"Chưa đạt"| A6["Chọn Từ chối (Rejected) & nhập Lý do cụ thể"]
        A4 -->|"Vi phạm nghiêm trọng"| A7["Chọn Khóa tài khoản / Khóa xe (Suspended/Locked) & nhập Lý do"]
    end

    subgraph S2["Backend Admin Service & SQL Server"]
        A5 --> B1{"Xác nhận Role Admin & Lý do (nếu Từ chối/Khóa)?"}
        A6 --> B1
        A7 --> B1
        B1 -->|"Thiếu lý do"| A3
        B1 -->|"Hợp lệ"| B2["Cập nhật VerificationStatus / IsActive, VerifiedAt, VerifiedByUserId"]
        B2 --> B3["Ghi bản ghi vào AdminAuditLogs (OldValue, NewValue, Reason, IP)"]
        B3 --> B4["Tạo Notification & đẩy SignalR thông báo kết quả cho Tài xế"]
    end

    B4 --> Z(["Kết thúc"])
```
