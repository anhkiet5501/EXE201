# HƯỚNG DẪN: XEM GOOGLE ANALYTICS NGAY TRONG TRANG ADMIN

Trang mới: **Admin → Thống Kê Truy Cập** (`/admin/traffic`).
API: `GET /api/v1/admin/traffic/overview?days=7|30` (chỉ role Admin). Backend đọc Google Analytics 4 bằng **Data API** với một **service account**, trả số liệu tổng hợp (không có tên/email người dùng).

## 1. Trang hiển thị gì
- Đang online (~30 phút), người dùng hoạt động, người dùng mới, phiên, lượt xem trang.
- Lượt đăng nhập, đăng xuất, đăng ký, bài học hoàn thành, thanh toán Pro (kèm doanh thu).
- Biểu đồ đăng nhập/đăng xuất theo ngày, người dùng hoạt động theo ngày.
- Lý do đăng xuất (bấm đăng xuất / hết phiên), theo vai trò, theo gói Free/Pro.
- Trang xem nhiều nhất.
- Lưu tạm 5 phút để không gọi Google liên tục. Nút "Làm mới" đọc lại (trong thời gian lưu tạm vẫn trả bản cũ).

## 2. Việc cần làm (làm một lần)

### Bước 1. Bật API và tạo service account (trên Google Cloud)
1. Vào https://console.cloud.google.com, chọn (hoặc tạo) một project.
2. **APIs & Services → Library**, tìm **Google Analytics Data API**, bấm **Enable**.
3. **IAM & Admin → Service Accounts → Create service account**, đặt tên (ví dụ `mimo-ga-reader`). Không cần gán role Cloud nào.
4. Mở service account vừa tạo → tab **Keys → Add key → Create new key → JSON**. File JSON được tải về máy. **Đây là bí mật**, không gửi vào chat, không commit vào git.
5. Chép **email của service account** (dạng `mimo-ga-reader@<project>.iam.gserviceaccount.com`).

### Bước 2. Cấp quyền xem cho service account trong GA
1. Mở https://analytics.google.com → **Quản trị** (biểu tượng bánh răng).
2. Ở cột **Tài sản**: **Quản lý quyền truy cập tài sản → dấu +, Thêm người dùng**.
3. Dán email service account, chọn vai trò **Người xem (Viewer)**, bỏ chọn gửi email thông báo, bấm **Thêm**.

### Bước 3. Lấy Mã tài sản (Property ID)
**Quản trị → Cài đặt tài sản → Chi tiết tài sản**: góc trên bên phải có **Mã tài sản** (một dãy số, ví dụ `412345678`).
Không dùng mã `G-SBM49KZN59` và cũng không dùng mã luồng `16351027175`.

### Bước 4. Đặt biến môi trường trên Render (người quản Render làm)
Render → service `mimo-be-api` → **Environment**, thêm:

| Key | Value |
|---|---|
| `GoogleAnalytics__PropertyId` | Mã tài sản ở bước 3 |
| `GoogleAnalytics__ServiceAccountJson` | Toàn bộ nội dung file JSON ở bước 1 |

Nếu Render khó dán nhiều dòng, mã hóa file thành Base64 và dùng key `GoogleAnalytics__ServiceAccountJsonBase64` thay cho `...ServiceAccountJson`.
Sau đó **Save Changes → Manual Deploy**.

### Bước 5. Đăng ký định nghĩa tùy chỉnh trong GA (để có biểu đồ vai trò, gói, lý do đăng xuất)
**Quản trị → Định nghĩa tùy chỉnh → Phương diện tùy chỉnh → Tạo phương diện tùy chỉnh**:

| Tên | Phạm vi | Thông số sự kiện / thuộc tính người dùng |
|---|---|---|
| role | Người dùng | `role` |
| plan | Người dùng | `plan` |
| reason | Sự kiện | `reason` |
| method | Sự kiện | `method` |
| account_type | Sự kiện | `account_type` |

Dữ liệu chỉ có từ lúc đăng ký trở đi và mất khoảng 24 giờ. Chưa đăng ký thì các biểu đồ đó trống (trang có ghi chú nhắc).

## 3. Kiểm tra
1. Đăng nhập tài khoản **Admin** trên web, vào **Thống Kê Truy Cập**.
2. Nếu thấy "Chưa kết nối Google Analytics": thiếu 1 trong 2 biến môi trường hoặc chưa deploy lại.
3. Nếu báo "Service account chưa có quyền xem...": làm lại Bước 2 (đúng email, đúng tài sản) và kiểm tra đã bật Data API ở Bước 1.
4. Nếu báo "Không tìm thấy tài sản...": sai Mã tài sản (Bước 3).
5. "Đang online" hiện gần như ngay. Các số khác có thể trễ vài giờ.

## 4. Lưu ý
- Số liệu chỉ tính người đã **đồng ý cookie** và không dùng trình chặn quảng cáo, nên thấp hơn thực tế.
- GA **không** cho biết ai đã đăng nhập khi nào. Muốn có lịch sử đăng nhập theo từng người, cần bảng riêng trong database MIMO (chưa làm).
- Không có thay đổi cấu trúc database.

## 5. Những gì đã làm trong code
**Backend**
- `Mimo.Application/Helper/Analytics/GoogleAnalyticsOptions.cs`: cấu hình.
- `Mimo.Application/DTOs/Admin/AdminTrafficDtos.cs`, `Services/IAdminTrafficService.cs`.
- `Mimo.Infrastructure/Core/Analytics/GoogleAnalyticsTrafficService.cs`: gọi GA Data API (REST, dùng `Google.Apis.Auth` có sẵn, không thêm gói NuGet mới); 4 báo cáo cốt lõi trong một lần gọi; các báo cáo tùy chọn (vai trò, gói, lý do, doanh thu, thời gian thực) lỗi thì bỏ qua, không làm hỏng cả trang; lưu tạm bằng `IMemoryCache`.
- `Mimo.API/Controllers/AdminTrafficController.cs`: chỉ Admin.
- `appsettings.json`, `render.yaml`, `.env.example`, `DependencyInjection.cs`.

**Frontend**
- `src/pages/admin/AdminTrafficPage.jsx`, route `/admin/traffic`, mục menu "Thống Kê Truy Cập", `adminService.getTrafficOverview`.

## 6. Đã kiểm tra / chưa kiểm tra
- `dotnet build` 0 lỗi 0 cảnh báo; `vite build` pass.
- Giao diện đã xem trên trình duyệt với máy chủ giả (dữ liệu mẫu): đủ thẻ số, biểu đồ, phân loại; trạng thái "Chưa kết nối Google Analytics" hiển thị đúng.
- **Chưa gọi Google thật** (cần khóa service account và Mã tài sản của bạn). Tên chỉ số/phương diện theo tài liệu GA4 Data API; nếu có báo cáo nào bị Google từ chối, các biểu đồ còn lại vẫn hiện và lỗi được ghi vào log của backend.
