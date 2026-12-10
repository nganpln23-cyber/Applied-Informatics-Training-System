# Báo cáo 08 — Đổi tông màu sang trắng + xanh dương Office, gộp nút đăng nhập/đăng ký

- **Ngày:** 2026-12-10
- **Nhánh:** `integration/all-members`
- **Yêu cầu:**
  - Màu chủ đạo trắng và xanh dương của tin học văn phòng, không dùng màu đen/nền tối.
  - Đăng nhập và đăng ký dùng chung một nút; trong trang đăng nhập có chỗ để chuyển sang đăng ký tài khoản mới.

## Đã sửa gì

| Phần | Thay đổi |
|---|---|
| Màu sắc (`wwwroot/css/theme.css`, viết lại) | Nền trắng/xanh rất nhạt, màu chính xanh dương `#1e63c4`. Sidebar gradient xanh dương, mục đang mở nền trắng chữ xanh. Tiêu đề màu xanh đậm `#17396b` thay cho đen. Thẻ số liệu theo màu các ứng dụng Office: Word (xanh dương), Excel (xanh lá), PowerPoint (cam đỏ), OneNote (tím) |
| Bỏ chế độ tối | Gỡ nút sáng/tối ở mọi layout, gỡ code chế độ tối trong `theme.js` và `_ThemeHead`. Lựa chọn tối đã lưu trong trình duyệt bị xoá |
| Một nút đăng nhập (`_LoginPartial.cshtml`) | Khách chỉ thấy nút **Sign in**. Đã bỏ link Register trên header |
| Trang đăng nhập (`Views/Account/Login.cshtml`) | Dưới form có khối "New to the platform?" với nút **Create a new account** dẫn sang trang đăng ký |
| Trang chủ | Hero xanh dương có đường cong trắng ở đáy. Dải chữ chạy nền trắng chữ xanh. Thẻ tính năng mỗi thẻ một màu Office. Mọi nút kêu gọi giờ là một nút **Sign in to start** |
| `exam.css` (Member 3) | Đổi tên biến màu theo theme mới |
| `Views/Learner/Index.cshtml`, `Areas/Instructor/Views/Analytics/Index.cshtml` (Member 5) | Màu chú thích biểu đồ đổi sang xanh dương |

## Thay đổi theo từng thành viên

| Thành viên | Đã sửa gì |
|---|---|
| Member 1 (chan325-ndc) | `_LoginPartial` (bỏ link Register, nút "Sign in"), `Login.cshtml` (thêm khối tạo tài khoản mới), các layout bỏ nút sáng/tối. Logic đăng nhập/đăng ký không đổi |
| Member 2 (Thinhhh) | Không sửa |
| Member 3 | `exam.css`: tên biến màu |
| Member 4 (HongHanh-software) | Không sửa |
| Member 5 (nganpln23-cyber) | 2 view: mã màu chú thích biểu đồ |

## Lưu ý cho mọi người
- Dùng biến `var(--ait-primary)`, `var(--ait-primary-50)`, `var(--ait-navy)`, `var(--ait-line)` thay cho mã màu cứng.
- Không còn chế độ tối, nên không cần viết CSS cho `[data-bs-theme="dark"]`.
- Màu thẻ KPI: `kpi-navy` = Word, `kpi-teal` = Excel, `kpi-amber` = PowerPoint, `kpi-violet` = OneNote, thẻ mặc định = xanh dương.

## Kiểm thử
- Build thành công.
- 35 trang của khách và 3 vai trò đều trả về 200, log không có lỗi.
- Đã chụp màn hình trang chủ, trang đăng nhập, dashboard Learner và Admin để kiểm tra màu và bố cục: không còn nền đen, header khách chỉ còn nút Sign in, trang đăng nhập có nút Create a new account.
