# Tài liệu Đặc tả Yêu cầu Phần mềm (SRS) – TruckLink

> **Phiên bản:** 1.0  
> **Phạm vi:** Toàn bộ 11 giai đoạn phát triển hệ thống TruckLink  
> **Tiêu chuẩn tham chiếu:** IEEE 830 / ISO/IEC/IEEE 29148 (tinh gọn phù hợp dự án ASP.NET Core MVC)

---

## 1. Giới thiệu & Định nghĩa Thuật ngữ

### 1.1. Mục đích tài liệu
Tài liệu này mô tả đầy đủ các **Yêu cầu Chức năng (Functional Requirements)**, **Yêu cầu Phi chức năng (Non-Functional Requirements)** và **Quy tắc Nghiệp vụ (Business Rules)** làm chuẩn mực kiểm chứng trong suốt quá trình thiết kế, lập trình và kiểm thử hệ thống TruckLink.

### 1.2. Bảng Thuật ngữ & Viết tắt
| Thuật ngữ | Giải thích |
| :--- | :--- |
| **Driver** | Tài xế xe tải sở hữu một hoặc nhiều phương tiện vận tải hàng hóa. |
| **Shipper** | Chủ hàng (cá nhân hoặc doanh nghiệp) có nhu cầu thuê xe vận chuyển hàng. |
| **Admin** | Quản trị viên hệ thống thực hiện kiểm duyệt, giám sát và xử lý khiếu nại. |
| **FCFS** | *First-Come, First-Served* – Cơ chế tài xế nhận chuyến hợp lệ đầu tiên sẽ được gán chuyến. |
| **Booking** | Bản ghi giao dịch xác nhận tài xế và phương tiện cụ thể đã nhận một chuyến hàng. |
| **Payload** | Tải trọng chở hàng cho phép của phương tiện (đơn vị: tấn). |
| **BodyType** | Kiểu thùng xe độc lập với loại xe (Mui bạt, Thùng kín, Cánh dơi, Đông lạnh, Xe sàn, Thùng ben...). |
| **Container 20ft/40ft** | Kích thước tiêu chuẩn container (20 feet / 40 feet) dùng cho xe đầu kéo hoặc xe chở container. |
| **RowVersion** | Cột kiểm soát đồng thời lạc quan (*Optimistic Concurrency*) của SQL Server (`rowversion` / `timestamp`). |
| **RBAC** | *Role-Based Access Control* – Phân quyền dựa trên vai trò ở tầng Backend. |
| **Ownership Check** | Kiểm tra quyền sở hữu tài nguyên (tài xế chỉ sửa xe của mình; chủ hàng chỉ quản lý chuyến của mình). |

---

## 2. Yêu cầu Chức năng (Functional Requirements)

### 2.1. Nhóm Công khai & Điều hướng (`FR-PUB`)
| Mã | Tên yêu cầu | Mô tả chi tiết |
| :--- | :--- | :--- |
| `FR-PUB-01` | Trang chủ TruckLink | Hiển thị logo, thanh điều hướng, banner giới thiệu, dịch vụ, lợi ích Tài xế, lợi ích Chủ hàng, quy trình hoạt động và footer. |
| `FR-PUB-02` | Trang Giới thiệu & Liên hệ | Cung cấp thông tin nền tảng, chính sách hoạt động và thông tin/biểu mẫu liên hệ hỗ trợ. |
| `FR-PUB-03` | Điều hướng theo trạng thái đăng nhập | Tự động hiển thị nút Đăng nhập/Đăng ký cho khách, hoặc liên kết vào Dashboard đúng vai trò (`Driver` / `Shipper` / `Admin`) khi đã đăng nhập. |

### 2.2. Nhóm Xác thực & Phân quyền (`FR-AUTH`)
| Mã | Tên yêu cầu | Mô tả chi tiết |
| :--- | :--- | :--- |
| `FR-AUTH-01` | Đăng ký Driver | Cho phép đăng ký tài khoản Tài xế với Họ tên, SĐT, Email, Mật khẩu, Xác nhận mật khẩu; tự động gán Role `Driver` và tạo hồ sơ `Drivers` ở trạng thái `Pending`. |
| `FR-AUTH-02` | Đăng ký Shipper | Cho phép đăng ký tài khoản Chủ hàng với Họ tên/Tên doanh nghiệp, SĐT, Email, Địa chỉ, Mật khẩu, Xác nhận mật khẩu; tự động gán Role `Shipper` và tạo hồ sơ `Shippers`. |
| `FR-AUTH-03` | Bảo vệ quyền Admin | Không cho phép đăng ký Role `Admin` từ giao diện công khai; tài khoản Admin chỉ được khởi tạo bởi cơ chế quản trị nội bộ an toàn. |
| `FR-AUTH-04` | Đăng nhập & Ghi nhớ | Đăng nhập bằng Email + Mật khẩu; kiểm tra `IsActive` (tài khoản chưa bị khóa); hỗ trợ Remember Me an toàn; báo lỗi rõ ràng khi sai thông tin. |
| `FR-AUTH-05` | Đăng xuất | Hủy phiên Cookie xác thực theo phương thức `POST` kèm CSRF token và chuyển về trang chủ. |
| `FR-AUTH-06` | Điều hướng & Bảo vệ Role | Sau khi đăng nhập điều hướng đúng Dashboard (`Driver`, `Shipper`, `Admin`); chặn truy cập chéo URL giữa các Area tại Backend (`[Authorize(Roles = "...")]`). |

### 2.3. Nhóm Tài xế & Quản lý Phương tiện (`FR-DRV`)
| Mã | Tên yêu cầu | Mô tả chi tiết |
| :--- | :--- | :--- |
| `FR-DRV-01` | Dashboard Tài xế | Hiển thị lời chào, trạng thái xác minh, số chuyến đang chạy, số chuyến hoàn thành, danh sách chuyến mới phù hợp, thông báo và menu điều hướng. |
| `FR-DRV-02` | Quản lý Hồ sơ Tài xế | Xem/sửa thông tin cá nhân, ảnh đại diện, SĐT, địa chỉ, số CCCD, thông tin GPLX; xem trạng thái xác minh và lý do từ chối (nếu có). |
| `FR-DRV-03` | Nộp Giấy tờ Xác minh | Cho phép tài xế tải lên CCCD, GPLX và giấy tờ phương tiện (`DriverDocuments`) để Admin kiểm duyệt. |
| `FR-DRV-04` | Đăng ký Đa phương tiện | Một tài xế có thể thêm nhiều phương tiện với: biển số xe, loại xe (`VehicleTypes`), tải trọng (`LoadCapacities` + `PayloadCapacityTons`), kiểu thùng (`VehicleBodyTypes`), kích thước thùng (D×R×C), thể tích (`m³`), cấu hình Container (20ft/40ft), ảnh xe, giấy đăng ký xe, giấy đăng kiểm. |
| `FR-DRV-05` | Quản lý Danh sách Xe | Xem danh sách, xem chi tiết, sửa, xóa mềm phương tiện thuộc sở hữu của chính tài xế; theo dõi trạng thái duyệt (`Pending`, `Verified`, `Rejected`, `Locked`). |
| `FR-DRV-06` | Tái kiểm duyệt khi sửa thông số lõi | Khi tài xế chỉnh sửa biển số, loại xe, tải trọng, kiểu thùng hoặc giấy tờ đăng ký/đăng kiểm của xe đã duyệt, hệ thống chuyển trạng thái xe về `Pending` để Admin kiểm duyệt lại. |
| `FR-DRV-07` | Kiểm soát sở hữu Xe | Chặn mọi yêu cầu xem/sửa/xóa xe của tài xế khác ngay tại Backend. |

### 2.4. Nhóm Chủ hàng & Đăng chuyến (`FR-SHP`)
| Mã | Tên yêu cầu | Mô tả chi tiết |
| :--- | :--- | :--- |
| `FR-SHP-01` | Dashboard Chủ hàng | Hiển thị tổng số chuyến đã đăng và thống kê theo các trạng thái: đang tìm tài xế, đã có tài xế, đang vận chuyển, hoàn thành, đã hủy. |
| `FR-SHP-02` | Quản lý Hồ sơ Chủ hàng | Xem/chỉnh sửa thông tin cá nhân hoặc doanh nghiệp, SĐT, địa chỉ, mã số thuế và trạng thái xác minh. |
| `FR-SHP-03` | Đăng chuyến hàng | Tạo chuyến mới với đầy đủ 3 nhóm dữ liệu: Thông tin hàng hóa (tên, loại, mô tả, số lượng, khối lượng, kích thước, thể tích, ảnh), Thông tin vận chuyển (tỉnh/địa chỉ lấy & giao, thời gian lấy & giao dự kiến, giá cước đề xuất, ghi chú) và Yêu cầu phương tiện (loại xe, tải trọng tối thiểu, kiểu thùng, kích thước tối thiểu, container 20ft/40ft nếu có, yêu cầu đặc biệt). |
| `FR-SHP-04` | Quản lý & Lọc Chuyến | Xem danh sách chuyến đã đăng của riêng mình; lọc theo khoảng ngày và trạng thái; xem chi tiết chuyến. |
| `FR-SHP-05` | Chỉnh sửa & Hủy Chuyến | Chỉ cho phép sửa chuyến khi còn ở trạng thái `Open`; cho phép hủy chuyến theo đúng điều kiện cho phép (nhập lý do hủy). |
| `FR-SHP-06` | Xem Thông tin Tài xế | Hiển thị họ tên, ảnh đại diện, SĐT, biển số xe, loại xe, tải trọng, trạng thái xác minh **chỉ sau khi** chuyến đã được tài xế nhận thành công (`Assigned` trở đi). |

### 2.5. Nhóm Marketplace Tìm kiếm & Lọc Chuyến (`FR-MKT`)
| Mã | Tên yêu cầu | Mô tả chi tiết |
| :--- | :--- | :--- |
| `FR-MKT-01` | Danh sách Chuyến `Open` | Hiển thị các chuyến đang tìm tài xế kèm điểm lấy/giao, loại hàng, khối lượng, yêu cầu xe, thời gian lấy hàng, giá cước, ngày đăng. |
| `FR-MKT-02` | Bộ lọc Đa tiêu chí | Lọc theo: Tỉnh/Thành đi, Tỉnh/Thành đến, tải trọng, kiểu thùng, loại xe, khoảng giá cước, ngày lấy hàng, loại hàng hóa. |
| `FR-MKT-03` | Lọc Chuyến Phù hợp Xe (Backend) | Cung cấp bộ lọc/gợi ý theo xe đã duyệt của tài xế; kiểm tra đối chiếu tải trọng, loại xe, kiểu thùng, kích thước/thể tích và container 20ft/40ft ngay tại tầng Backend. |
| `FR-MKT-04` | Sắp xếp & Phân trang | Hỗ trợ sắp xếp theo giá cước (tăng/giảm) và ngày đăng (mới nhất/cũ nhất); phân trang phía máy chủ (`Skip`/`Take`), có giao diện Empty State khi không có kết quả. |
| `FR-MKT-05` | Chi tiết Chuyến trên Marketplace | Hiển thị toàn bộ thông tin hàng hóa, bốc dỡ, thời gian, giá cước, yêu cầu phương tiện, ghi chú, trạng thái tương thích xe và nút **Nhận chuyến**. |

### 2.6. Nhóm Nhận chuyến & Đặt chuyến FCFS (`FR-BKG`)
| Mã | Tên yêu cầu | Mô tả chi tiết |
| :--- | :--- | :--- |
| `FR-BKG-01` | Kiểm tra Điều kiện Nhận chuyến | Backend kiểm tra: tài xế đã đăng nhập & không bị khóa, `Driver.VerificationStatus == Verified`, xe được chọn thuộc sở hữu tài xế & `Vehicle.VerificationStatus == Verified` & `IsAvailable == true`, chuyến ở trạng thái `Open`, xe đáp ứng đủ `ShipmentRequirements`. |
| `FR-BKG-02` | Xử lý Đồng thời (FCFS) | Bao bọc quá trình nhận chuyến trong Database Transaction; sử dụng `RowVersion` trên `Shipments` và Filtered Unique Index trên `Bookings` để đảm bảo chỉ đúng 1 tài xế thành công khi có nhiều yêu cầu đồng thời. |
| `FR-BKG-03` | Cập nhật Sau Nhận chuyến | Tạo bản ghi `Bookings` (`Status = Active`), gán `AssignedDriverId` và `AssignedVehicleId` vào `Shipments`, đổi trạng thái sang `Assigned`, ghi `ShipmentStatusHistories`, ghi nhận thời điểm `AssignedAt`, gửi thông báo cho Shipper. |
| `FR-BKG-04` | Xử lý Lỗi Nghiệp vụ | Trả thông báo thân thiện cho 7 trường hợp: chuyến đã có người nhận, chuyến đã hủy, tài xế chưa xác minh, xe không phù hợp, không có xe hợp lệ, xung đột đồng thời, lỗi kết nối DB. |
| `FR-BKG-05` | Lịch sử Nhận chuyến | Lưu vết đầy đủ `Bookings` gồm chuyến, tài xế, xe sử dụng, giá nhận, thời gian nhận, trạng thái Booking. |

### 2.7. Nhóm Quản lý Quá trình Vận chuyển (`FR-TRK`)
| Mã | Tên yêu cầu | Mô tả chi tiết |
| :--- | :--- | :--- |
| `FR-TRK-01` | Vòng đời 9 Trạng thái | Hỗ trợ đầy đủ: `Open`, `Assigned`, `GoingToPickup`, `PickedUp`, `InTransit`, `Delivered`, `Completed`, `Cancelled`, `Disputed`. |
| `FR-TRK-02` | Tài xế Cập nhật Tiến độ | Chỉ tài xế được gán của chuyến mới được cập nhật tuần tự các bước đến `Delivered`, kèm ghi chú và tùy chọn/bắt buộc tải ảnh minh chứng nhận/giao hàng. |
| `FR-TRK-03` | Chủ hàng Xác nhận Hoàn thành | Chỉ chủ hàng tạo chuyến mới được xác nhận `Delivered` → `Completed`; tăng `CompletedTripsCount` của tài xế. |
| `FR-TRK-04` | Báo cáo Sự cố / Khiếu nại | Tài xế ghi chú sự cố; chủ hàng hoặc tài xế có thể báo cáo tranh chấp chuyển chuyến sang `Disputed` (khi đang trong quá trình thực hiện) và tạo bản ghi `Complaints`. |
| `FR-TRK-05` | Ghi Lịch sử Trạng thái | Mọi chuyển đổi trạng thái đều bắt buộc tạo 1 dòng trong `ShipmentStatusHistories` (người thực hiện, trạng thái cũ, trạng thái mới, thời gian, ghi chú, ảnh minh chứng). |
| `FR-TRK-06` | Chặn Chuyển Trạng thái Tùy tiện | Backend kiểm tra ma trận chuyển trạng thái hợp lệ (ví dụ: không thể chuyển từ `Assigned` sang `Completed` bỏ qua `Delivered`). |

### 2.8. Nhóm Quản trị Admin (`FR-ADM`)
| Mã | Tên yêu cầu | Mô tả chi tiết |
| :--- | :--- | :--- |
| `FR-ADM-01` | Dashboard & Biểu đồ | Hiển thị 8 chỉ số KPI tổng quan và biểu đồ thống kê chuyến hàng / tăng trưởng theo thời gian. |
| `FR-ADM-02` | Quản lý & Duyệt Tài xế | Tìm kiếm, xem chi tiết hồ sơ + giấy tờ, duyệt/từ chối xác minh (có lý do), khóa/mở khóa tài khoản tài xế. |
| `FR-ADM-03` | Quản lý Chủ hàng | Xem danh sách, hồ sơ, lịch sử đăng chuyến, duyệt xác minh hoặc khóa/mở khóa tài khoản chủ hàng. |
| `FR-ADM-04` | Kiểm duyệt Phương tiện | Kiểm tra ảnh xe, đăng ký, đăng kiểm; duyệt/từ chối hoặc khóa phương tiện vi phạm. |
| `FR-ADM-05` | Quản lý Danh mục Xe | Thêm/sửa/ẩn hiện danh mục `VehicleTypes`, `VehicleBodyTypes`, `LoadCapacities`. |
| `FR-ADM-06` | Giám sát Chuyến hàng | Xem toàn bộ chuyến hàng, lọc trạng thái, xem lịch sử vận chuyển, can thiệp hủy/khóa chuyến khi có căn cứ. |
| `FR-ADM-07` | Xử lý Khiếu nại | Xem danh sách khiếu nại, bằng chứng, cập nhật kết quả xử lý, ghi chú và đồng bộ trạng thái chuyến liên quan (nếu đang `Disputed`). |
| `FR-ADM-08` | Nhật ký Kiểm toán | Tự động ghi nhận mọi thao tác quản trị quan trọng vào `AdminAuditLogs`. |

### 2.9. Nhóm Thông báo Thời gian thực, Đánh giá & Khiếu nại (`FR-RTN`, `FR-REV`, `FR-CMP`)
| Mã | Tên yêu cầu | Mô tả chi tiết |
| :--- | :--- | :--- |
| `FR-RTN-01` | Lưu & Xem Thông báo | Mọi thông báo nghiệp vụ được lưu vào bảng `Notifications`, hiển thị chuông thông báo, số chưa đọc và đánh dấu đã đọc. |
| `FR-RTN-02` | SignalR Realtime | Đẩy sự kiện tức thì khi: tài xế nhận chuyến (tới Shipper), có chuyến mới phù hợp (tới nhóm Driver đủ điều kiện), thay đổi trạng thái vận chuyển (tới Shipper/Driver liên quan). |
| `FR-RTN-03` | Bảo mật Payload SignalR | Chỉ gửi thông báo qua `Clients.User(userId)` hoặc nhóm được xác thực; không broadcast số điện thoại hay thông tin cá nhân công khai. |
| `FR-REV-01` | Đánh giá sau Hoàn thành | Sau khi chuyến đạt `Completed`, Shipper (và/hoặc Driver) được gửi 1 đánh giá (1–5 sao + nhận xét), cập nhật `AverageRating`. |
| `FR-CMP-01` | Gửi & Theo dõi Khiếu nại | Cho phép Shipper/Driver tạo khiếu nại gắn với `ShipmentId`, tải ảnh bằng chứng và theo dõi kết quả xử lý của Admin. |

---

## 3. Yêu cầu Phi chức năng (Non-Functional Requirements)

| Nhóm | Mã | Yêu cầu cụ thể |
| :--- | :--- | :--- |
| **Bảo mật** | `NFR-SEC-01` | Mật khẩu phải được băm bằng ASP.NET Core Identity (`PasswordHasher`), tuyệt đối không lưu plain text. |
| **Bảo mật** | `NFR-SEC-02` | Cookie xác thực cấu hình `HttpOnly = true`, `SameSite = Lax` (hoặc `Strict`), `SecurePolicy` phù hợp HTTPS. |
| **Bảo mật** | `NFR-SEC-03` | Mọi form `POST`/`PUT`/`DELETE` phải có `[ValidateAntiForgeryToken]` chống CSRF. |
| **Bảo mật** | `NFR-SEC-04` | Phân quyền Role (`[Authorize(Roles = ...)]`) và kiểm tra quyền sở hữu tài nguyên bắt buộc ở Backend. |
| **Bảo mật** | `NFR-SEC-05` | Không lưu chuỗi kết nối Database trong mã nguồn git; dùng `dotnet user-secrets` ở môi trường Dev và biến môi trường ở Production. |
| **Bảo mật** | `NFR-SEC-06` | Không ghi mật khẩu, token, CCCD, GPLX hoặc thông tin cá nhân nhạy cảm ra file log. |
| **Bảo mật** | `NFR-SEC-07` | Tệp tải lên phải kiểm tra phần mở rộng, Content-Type, giới hạn dung lượng (ví dụ ≤ 5 MB/tệp) và đổi tên thành GUID; giấy tờ nhạy cảm lưu ngoài `wwwroot` và phục vụ qua Controller kiểm tra quyền. |
| **Hiệu năng** | `NFR-PERF-01` | Mọi thao tác CSDL và I/O đều sử dụng `async`/`await` không đồng bộ. |
| **Hiệu năng** | `NFR-PERF-02` | Danh sách lớn (Marketplace, Admin tables, Notifications) bắt buộc phân trang phía máy chủ, sử dụng `.AsNoTracking()` cho truy vấn chỉ đọc và tránh lỗi N+1 query. |
| **Hiệu năng** | `NFR-PERF-03` | Tạo Index hợp lý cho các cột lọc phổ biến (`Status`, `PickupProvince`, `DeliveryProvince`, `PickupTime`, `UserId`). |
| **Đồng thời** | `NFR-CONC-01` | Cơ chế nhận chuyến FCFS phải chịu được nhiều tài xế nhấn nhận cùng lúc mà chỉ tạo tối đa 1 `Booking` hiệu lực. |
| **Khả dụng** | `NFR-USA-01` | Giao diện Responsive trên Desktop (≥ 992px), Tablet (768px–991px) và Mobile (< 768px); tiếng Việt có dấu chuẩn xác. |
| **Khả dụng** | `NFR-USA-02` | Mọi trang danh sách và thao tác đều có trạng thái Đang tải (Loading), Rỗng (Empty State) và Báo lỗi thân thiện (Error State). |
| **Bảo trì** | `NFR-MNT-01` | Code tách rõ ViewModels – Controllers – Services – Entities; quản lý thay đổi CSDL 100% bằng EF Core Migrations. |

---

## 4. Quy tắc Nghiệp vụ Trọng yếu (Business Rules)

- **`BR-01` – Điều kiện xác minh Tài xế:** Tài xế mới đăng ký có `VerificationStatus = Pending`. Chỉ tài xế có `VerificationStatus == Verified` và tài khoản `IsActive == true` mới được phép nhận chuyến trên Marketplace.
- **`BR-02` – Điều kiện xác minh Phương tiện:** Một tài xế có thể sở hữu nhiều phương tiện, nhưng chỉ phương tiện có `VerificationStatus == Verified`, `IsAvailable == true`, `IsDeleted == false` (và chưa hết hạn đăng kiểm nếu cấu hình kiểm tra) mới hợp lệ để chọn khi nhận chuyến.
- **`BR-03` – Tách biệt thuộc tính Phương tiện:** Loại phương tiện (`VehicleType`), Tải trọng (`LoadCapacity` / `PayloadCapacityTons`), Kiểu thùng (`VehicleBodyType`) và Kích thước Container (`ContainerSizeFeet`: 20ft/40ft) phải được quản lý thành các trường/bảng độc lập; tuyệt đối không gộp vào một chuỗi duy nhất.
- **`BR-04` – Chính sách Đăng chuyến của Chủ hàng:** Chủ hàng mới đăng ký có `VerificationStatus = Pending` và `IsActive = true`. Chủ hàng có `IsActive == true` được phép đăng chuyến ngay (để giảm rào cản trải nghiệm), đồng thời Admin có thể duyệt `Verified` (hiển thị huy hiệu "Chủ hàng đã xác minh") hoặc khóa (`Suspended` / `IsActive = false`) nếu vi phạm.
- **`BR-05` – Quy tắc 1 Chuyến – 1 Tài xế chính:** Tại một thời điểm, một chuyến hàng (`Shipment`) chỉ có tối đa **một** `Booking` ở trạng thái hiệu lực (`Active` hoặc `Completed`) và chỉ gắn tối đa một `AssignedDriverId`. Một tài xế có thể thực hiện nhiều chuyến khác nhau theo thời gian.
- **`BR-06` – Cơ chế FCFS & Chống nhận trùng:** Khi nhiều tài xế nhận cùng một chuyến đồng thời, giao dịch đầu tiên cập nhật thành công `RowVersion` trên bảng `Shipments` và chèn được bản ghi `Bookings` (được bảo vệ bởi Filtered Unique Index `UX_Bookings_Shipment_Active`) sẽ thắng; mọi yêu cầu đến sau nhận thông báo chuyến đã có người nhận.
- **`BR-07` – Đối chiếu Phương tiện tại Backend (Matching):** Một phương tiện `V` chỉ được xem là phù hợp với yêu cầu `R` của chuyến hàng khi thỏa mãn đồng thời:
  1. `V.VehicleTypeId == R.RequiredVehicleTypeId`
  2. Nếu `R.RequiredBodyTypeId != null` thì `V.BodyTypeId == R.RequiredBodyTypeId`
  3. `V.PayloadCapacityTons >= R.MinPayloadTons`
  4. Nếu `R.RequiredContainerSizeFeet != null` thì `V.ContainerSizeFeet == R.RequiredContainerSizeFeet`
  5. Nếu `R.MinLengthMeters / MinWidthMeters / MinHeightMeters / MinVolumeM3` có giá trị thì kích thước/thể tích tương ứng của `V` phải lớn hơn hoặc bằng mức tối thiểu (nếu xe không khai báo kích thước chi tiết thì không đạt điều kiện có ràng buộc kích thước).
- **`BR-08` – Bảo mật Thông tin Liên hệ Tài xế:** Thông tin liên hệ chi tiết của tài xế (SĐT, biển số xe gắn chuyến, ảnh đại diện, tên đầy đủ) **không** hiển thị công khai và **chỉ** hiển thị cho Chủ hàng sở hữu chuyến sau khi trạng thái chuyến đạt `Assigned` trở đi (hoặc cho Admin).
- **`BR-09` – Ma trận Chuyển Trạng thái Hợp lệ (9 trạng thái):**

| Trạng thái hiện tại | Trạng thái kế tiếp hợp lệ | Vai trò được phép | Điều kiện bắt buộc |
| :--- | :--- | :--- | :--- |
| `Open` | `Assigned` | `Driver` | Đạt `BR-01`, `BR-02`, `BR-06`, `BR-07` |
| `Open` | `Cancelled` | `Shipper`, `Admin` | Nhập lý do hủy |
| `Assigned` | `GoingToPickup` | `Driver` (được gán) | Đúng tài xế nhận chuyến |
| `Assigned` | `Cancelled` | `Shipper`, `Admin` | Chưa lấy hàng; nhập lý do hủy; cập nhật Booking sang `Cancelled` |
| `GoingToPickup` | `PickedUp` | `Driver` (được gán) | Ghi nhận thời điểm nhận hàng (khuyến nghị ảnh) |
| `GoingToPickup` | `Disputed` | `Driver`, `Shipper`, `Admin` | Có mô tả sự cố / khiếu nại |
| `PickedUp` | `InTransit` | `Driver` (được gán) | Xác nhận rời điểm bốc hàng |
| `PickedUp` | `Disputed` | `Driver`, `Shipper`, `Admin` | Có mô tả sự cố / khiếu nại |
| `InTransit` | `Delivered` | `Driver` (được gán) | Có ảnh xác nhận giao hàng hoặc ghi chú bàn giao |
| `InTransit` | `Disputed` | `Driver`, `Shipper`, `Admin` | Có mô tả sự cố / khiếu nại |
| `Delivered` | `Completed` | `Shipper` (chủ chuyến) | Chủ hàng xác nhận đã giao đủ |
| `Delivered` | `Disputed` | `Shipper`, `Admin` | Có mô tả sự cố / khiếu nại |
| `Disputed` | `Completed` / `Cancelled` | `Admin` | Sau khi xử lý khiếu nại và ghi `ResolutionNote` |

- **`BR-10` – Kiểm soát Quyền sở hữu Backend:** Mọi thao tác đọc chi tiết nhạy cảm, sửa, xóa hoặc cập nhật trạng thái phải kiểm tra ID chủ sở hữu so với `UserId` đang đăng nhập tại Controller/Service.
- **`BR-11` – Khởi tạo Admin An toàn:** Tuyệt đối không đặt mật khẩu Admin mặc định yếu trong mã nguồn hay Migration. Tài khoản Admin đầu tiên được tạo thông qua cấu hình bảo mật (User Secrets / biến môi trường / CLI seed có điều kiện chỉ chạy khi chưa có Admin).
- **`BR-12` – Nhật ký Trạng thái Bắt buộc:** Không một API hay Action nào được phép thay đổi `Shipments.Status` mà không đồng thời ghi bản ghi `ShipmentStatusHistories`.
- **`BR-13` – Khóa Chỉnh sửa Chuyến sau Khi Nhận:** Chủ hàng không được sửa hàng hóa, địa điểm, thời gian, giá cước hoặc yêu cầu xe sau khi chuyến rời trạng thái `Open`.
- **`BR-14` – Kiểm toán Thao tác Admin:** Mọi hành động duyệt/từ chối/khóa tài xế, chủ hàng, phương tiện, hủy chuyến và xử lý khiếu nại của Admin phải lưu vào `AdminAuditLogs`.
- **`BR-15` – Đánh giá Hợp lệ:** Chỉ được đánh giá sau khi chuyến đạt `Completed`; mỗi người tham gia chỉ được đánh giá 1 lần cho mỗi chuyến (`UNIQUE(ShipmentId, ReviewerUserId)`).
- **`BR-16` – An toàn Tệp tải lên:** Chỉ chấp nhận định dạng ảnh/tài liệu cho phép (`.jpg`, `.jpeg`, `.png`, `.webp`, `.pdf` cho giấy tờ), kiểm tra magic bytes/content-type và không thực thi script từ thư mục upload.
