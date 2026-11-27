# ĐĂNG NHẬP GOOGLE VÀ QUÊN MẬT KHẨU

## 1. Những gì đã sửa

### Đợt 1: Vá lỗ hổng đăng nhập Google (Backend)
- Bỏ nhánh token giả `mock_google_*` (trước đây chạy ở mọi môi trường: ai cũng đăng nhập được vào tài khoản Gmail bất kỳ).
- Bắt buộc `GoogleAuth:ClientId` (trước đây code đọc sai tên `Google:ClientId` nên không kiểm tra audience). Thiếu cấu hình trả 503.
- Kiểm tra `email_verified`.
- Tài khoản mới qua Google luôn là Học viên (bỏ trường `role` trong request).
- Tài khoản Admin không đăng nhập bằng Google.
- Khi Google khớp lần đầu với tài khoản đăng ký bằng mật khẩu: **mật khẩu cũ bị vô hiệu** và phiên cũ bị thu hồi (chống người khác đăng ký trước bằng email của nạn nhân). Chủ tài khoản đặt mật khẩu mới qua "Quên mật khẩu".

### Đợt 2: Nút Google trên web (Frontend)
- Nút chính thức (Google Identity Services) ở trang đăng nhập và đăng ký (chỉ loại "Người học"). Chưa có `VITE_GOOGLE_CLIENT_ID` thì ẩn.
- Gỡ nút Google/Facebook/Apple giả.
- "Cổng vào nhanh 5 Role mẫu" và mật khẩu mẫu chỉ còn khi chạy local.

### Đợt 3: Quên mật khẩu
- Gửi email qua **API HTTPS của Brevo** (gói free của Render chặn cổng SMTP). Không có API key thì dùng SMTP (local).
- Email chứa liên kết `/reset-password?token=...`; trang mới để nhập mật khẩu.
- Mã có chữ ký HMAC, hạn 30 phút, **tự hết hiệu lực khi mật khẩu đổi** (dùng một lần), không cần Redis, không đổi database.
- Đổi mật khẩu xong: xóa refresh token, thu hồi phiên. Nếu không có Redis, access token cũ vẫn dùng được tối đa 60 phút.
- Lỗi gửi email chỉ ghi log, luôn trả cùng một thông báo (không dò được email đã đăng ký).

## 2. Việc cần làm để chạy trên web

### A. Google (không có thông tin bí mật)
1. https://console.cloud.google.com → **APIs & Services → OAuth consent screen**: cấu hình ứng dụng (External), điền tên và email hỗ trợ, **Publish** (hoặc thêm email người thử vào Test users).
2. **Credentials → Create credentials → OAuth client ID → Web application**.
3. **Authorized JavaScript origins**: `https://mimo-education.vercel.app` và `http://localhost:5173`. Không cần redirect URI.
4. Chép **Client ID** (dạng `...apps.googleusercontent.com`).
5. Render: `GoogleAuth__ClientId` = Client ID. Vercel: `VITE_GOOGLE_CLIENT_ID` = cùng giá trị (hoặc ghi vào `Mimo_EXE201_FE/.env.production`).

### B. Email (Brevo)
1. Tạo tài khoản https://www.brevo.com, vào **Senders** và xác minh địa chỉ email gửi.
2. **SMTP & API → API Keys**: tạo khóa (BÍ MẬT, không gửi vào chat, không commit).
3. Render: `MailSettings__SenderEmail` = email đã xác minh; `MailSettings__BrevoApiKey` = khóa. Nếu web đổi tên miền thì sửa `PasswordReset__FrontendBaseUrl`.
4. Gửi từ địa chỉ Gmail qua dịch vụ ngoài dễ vào thư rác; có tên miền riêng thì xác thực tên miền (SPF/DKIM).

### C. Deploy
Merge vào `main`, rồi Manual Deploy Render và Redeploy Vercel (biến `VITE_*` chỉ có hiệu lực sau khi build lại).

## 3. Cách thử sau khi deploy
1. Đăng nhập Google bằng một Gmail: vào được trang học.
2. Quên mật khẩu với email đã đăng ký: nhận email (xem cả thư rác), bấm liên kết, đặt mật khẩu mới, đăng nhập lại.
3. Bấm lại liên kết cũ: phải báo hết hiệu lực.
4. Gửi yêu cầu hai lần trong 60 giây: lần hai báo phải đợi.

## 4. Đã kiểm tra / chưa kiểm tra
- `dotnet build` 0 lỗi 0 cảnh báo; `vite build` pass; `oxlint` không lỗi.
- Mã đặt lại: kiểm thử riêng 14 ca (đúng, đổi mật khẩu, sai khóa, tráo nội dung, kéo dài hạn, chuỗi rác, hết hạn) đều đạt.
- API chạy cục bộ: token Google giả → 401 (không có Client ID → 503); mã đặt lại rác → 400; thiếu cấu hình email → 503.
- Trình duyệt (máy chủ giả): trang đặt lại mật khẩu báo lỗi và thành công đúng, mã bị xóa khỏi thanh địa chỉ; nút Google hiện, nút giả đã mất.
- **Chưa thử:** đăng nhập Google thật, gửi email thật, và các nhánh cần database (tạo/liên kết tài khoản, đổi mật khẩu).

## 5. Còn lại
- Nút "Phân hệ" nổi (`RoleSwitcher`) vẫn có ở mọi trang kể cả bản deploy; nó tạo phiên giả mà Backend từ chối. Nên ẩn khỏi bản deploy.
- Đăng ký bằng mật khẩu vẫn chưa xác minh email.
- Chưa giới hạn số yêu cầu theo IP.
