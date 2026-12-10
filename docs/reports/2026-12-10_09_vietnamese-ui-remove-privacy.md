# Báo cáo 09 — Chuyển giao diện sang tiếng Việt, xoá trang Privacy

- **Ngày:** 2026-12-10
- **Nhánh:** `integration/all-members`
- **Yêu cầu:** Đổi toàn bộ giao diện sang tiếng Việt và xoá các trang không cần thiết như Privacy.

## Đã sửa gì

| Phần | Thay đổi |
|---|---|
| Toàn bộ view (`Views/`, `Areas/`) | Dịch hết chữ hiển thị: tiêu đề, nút, nhãn, bảng, thông báo trống, placeholder, tooltip, hộp xác nhận. `<html lang="vi">`, tiêu đề tab kết thúc bằng "- Tin học ứng dụng" |
| Menu (`Helpers/UiIcons.cs`) | Tên mục và nhóm menu bằng tiếng Việt (Tổng quan, Luyện tập, Thi thử, Ngân hàng câu hỏi, Nhật ký hệ thống...) |
| Thông báo C# | Dịch TempData (thông báo thành công/lỗi), lỗi `AddModelError`, `ErrorMessage` của ViewModel, lỗi trong service (upload, sinh đề thi, ngân hàng câu hỏi, AI), e-mail đặt lại mật khẩu |
| JavaScript | Dịch chữ trong `exam.js` (lưu bài, xác nhận nộp), `assistant.js`, `practice.js`, `exam-form.js`, `site.js` (nút Hiện/Ẩn mật khẩu) |
| Enum | Thêm `[Display(Name = "...")]` cho độ khó (Dễ/Trung bình/Khó), loại câu hỏi, nguồn hoạt động, trạng thái AI, trạng thái bài thi, trạng thái bài nộp. View dùng `.ToDisplay()` để hiện tên tiếng Việt. Giá trị lưu trong DB không đổi |
| `Helpers/ViText.cs` (mới) | `ViText.Role()` (Admin → Quản trị viên...), `ToDisplay()` cho enum, `AuditAction()` dịch tên hành động trong nhật ký, `AiFeature()` dịch tên chức năng AI. Giá trị gốc trong DB vẫn là tiếng Anh nên dữ liệu cũ và bộ lọc vẫn chạy |
| `Helpers/VietnameseMessages.cs` (mới) | Lỗi Identity tiếng Việt (mật khẩu thiếu chữ hoa, trùng tên đăng nhập...). Thông báo validation mặc định tiếng Việt cho `[Required]`, `[StringLength]`, `[EmailAddress]`... khi không có `ErrorMessage` riêng. Tên trường tiếng Việt cho các `<label asp-for>` chưa có `[Display]` |
| `Program.cs` | Đăng ký các phần trên. Cho phép ký tự tiếng Việt trong HTML (không còn mã hoá thành `&#x...;`) |
| Trợ lý AI | Prompt yêu cầu AI luôn trả lời bằng tiếng Việt. Gợi ý dự phòng (khi không có AI) cũng bằng tiếng Việt |
| Xoá trang Privacy | Xoá `Views/Home/Privacy.cshtml`, action `Privacy` trong `HomeController`, link Privacy ở header và footer. `/Home/Privacy` giờ trả về 404 |

Không dịch: nội dung câu hỏi, tên học phần/đề thi demo trong DB, tên đăng nhập. Đây là dữ liệu, không phải chữ giao diện.

## Lỗi phát hiện và đã sửa trong lúc làm
- `Views/Shared/ExamManagement/Form.cshtml`: tên action `Edit` bị dịch nhầm thành "Sửa", đã trả lại `Edit` (nếu không, form sửa đề thi sẽ gửi sai địa chỉ).
- `Views/Home/Index.cshtml`: tên action `Dashboard` bị dịch nhầm, đã trả lại.
- `Areas/Instructor/Views/PracticalExercises/Create.cshtml`: có sẵn ký tự thừa `min="0"B` từ trước, đã xoá.

## Thay đổi theo từng thành viên

| Thành viên | Đã sửa gì |
|---|---|
| Member 1 (chan325-ndc) | Dịch view Account (đăng nhập, đăng ký, hồ sơ, đổi/quên mật khẩu), Admin Users/Modules/Topics/AuditLogs/Dashboard và thông báo trong controller tương ứng. Vai trò hiển thị tiếng Việt. Tên hành động nhật ký dịch khi hiển thị. Logic không đổi |
| Member 2 (Thinhhh) | Dịch view và thông báo ngân hàng câu hỏi (Instructor Questions, Admin QuestionBank), lỗi upload ảnh và kiểm tra đáp án. Độ khó, loại câu hỏi hiện tiếng Việt |
| Member 3 | Dịch Practice, Examination, quản lý đề thi, kết quả bài thi, `exam.js`, `exam-form.js`, thông báo sinh đề. Sửa lại action `Edit` bị dịch nhầm |
| Member 4 (HongHanh-software) | Dịch view và thông báo bài thực hành (học viên nộp bài, giảng viên tạo/chấm). Tiêu chí chấm mặc định đổi sang tiếng Việt. Xoá ký tự thừa ở form tạo bài |
| Member 5 (nganpln23-cyber) | Dịch Progress, Learner dashboard, Analytics, AI (gợi ý, câu nháp, thống kê sử dụng), `assistant.js`. Prompt AI trả lời bằng tiếng Việt. Thêm `ViText`, `VietnameseMessages`, xoá trang Privacy |

## Lưu ý cho mọi người
- Viết chữ giao diện mới bằng tiếng Việt.
- Không dịch giá trị kỹ thuật: tên action/controller, `value` của option, khoá TempData, hằng số `AuditActions`, `AIFeatures`, tên enum.
- Hiện enum ra màn hình bằng `@x.ToDisplay()`, vai trò bằng `@ViText.Role(role)`.
- Thêm hành động nhật ký mới thì bổ sung bản dịch trong `ViText.AuditAction`.

## Kiểm thử
- Build thành công.
- 50 trang (khách, học viên, giảng viên, quản trị, cả trang chi tiết/sửa/chấm) trả về 200, log không có lỗi. `/Home/Privacy` trả về 404.
- Quét chữ hiển thị trên các trang: chỉ còn tiếng Anh trong dữ liệu demo.
- Gửi form đăng ký sai: thông báo lỗi hiện tiếng Việt.
- Đã chụp màn hình dashboard học viên và nhật ký hệ thống để kiểm tra.
