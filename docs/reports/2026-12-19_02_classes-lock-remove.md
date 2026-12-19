# Báo cáo 02 – Lớp học, thời khoá biểu, khoá lớp và xoá học viên (GĐ2 + GĐ3)

- **Ngày:** 19/12/2026
- **Người thực hiện:** nganpln23-cyber (máy Thành viên 3)
- **Nhánh:** `integration/all-members`
- **Commit:** `feat(classes): classes, timetable, enrollment, lock and soft-delete with removal requests`
- **Yêu cầu gốc:** B1 (phân quyền ở backend), B2 (Môn học – Lớp – GV – HV, TKB 15 buổi), B7 (khoá và xoá), một phần C (badge trạng thái, nút Quay lại)

## 1. Đã làm

### Mô hình dữ liệu (migration `AddClassesAndEnrollments`, chỉ thêm 4 bảng mới)
- `Classes`: mã lớp (duy nhất), tên, môn học, **đúng 1 GV**, ngày bắt đầu / kết thúc (ràng buộc CHECK), số buổi (mặc định 15), thứ học, chế độ khoá.
- `ClassSessions`: thời khoá biểu từng buổi (ngày, giờ, phòng, nội dung).
- `ClassEnrollments`: ghi danh HV, khoá riêng từng HV, **xoá mềm** (người xoá, thời điểm, lý do).
- `EnrollmentRemovalRequests`: GV đề xuất xoá → Admin duyệt / từ chối.
- Sơ đồ chi tiết trong `docs/ERD.md`.

### Nghiệp vụ
- **TKB tự sinh:** chọn các thứ học trong tuần (VD: T2 + T5) cùng giờ và phòng; hệ thống xếp đủ số buổi kể từ ngày bắt đầu. Nếu khoảng ngày không đủ chỗ thì báo rõ ("chỉ xếp được 3 buổi, cần 15…"). Từng buổi sửa được; khi sửa lớp có thể chọn "Tạo lại thời khoá biểu".
- **Khoá lớp:**
  - Tự khoá sau ngày kết thúc. Trạng thái được tính lúc đọc, không cần job chạy nền.
  - Admin khoá / mở thủ công, ghi đè quy tắc theo ngày, có ghi chú.
  - Admin khoá riêng từng HV.
  - Khoá không xoá dữ liệu; HV vẫn xem lớp nhưng ở chế độ chỉ đọc. Lớp đã khoá không thêm HV mới.
- **Xoá HV (chỉ khi thêm nhầm):**
  - Chỉ Admin xoá; bắt buộc lý do ≥ 5 ký tự và có hộp xác nhận. Đây là xoá mềm (không xoá tài khoản), có mục "Lịch sử xoá học viên" và ghi nhật ký.
  - GV chỉ được gửi "Đề xuất xoá" kèm lý do. Admin duyệt thì HV bị xoá mềm; từ chối thì bắt buộc ghi chú.
  - Sau khi xoá có thể ghi danh lại.
- **Phân quyền ở backend:**
  - Admin thấy mọi lớp.
  - GV chỉ thấy lớp mình dạy; mở lớp khác trả 404. Gọi thẳng các action của Admin thì bị chuyển sang AccessDenied.
  - HV chỉ thấy lớp mình đang học; lớp đã bị xoá khỏi trả 404.
- **Đổi nhãn "Học phần" → "Môn học"** trên toàn bộ giao diện. Chỉ đổi chữ hiển thị, không đổi tên bảng hay tên lớp C#.

### Giao diện
- Admin: menu "Lớp học" và "Đề xuất xoá học viên".
- GV: menu "Lớp của tôi".
- HV: menu "Lớp của tôi" (thẻ lớp, buổi học kế tiếp, TKB).
- `Helpers/StatusBadges.cs`: badge màu dùng chung (xanh = đang mở / đã duyệt, đỏ = đã khoá / bị từ chối, vàng = chờ duyệt).
- `_NavButtons` (partial dùng chung): nút "Quay lại" có icon mũi tên trái, chữ và tooltip, luôn nằm cùng một vị trí. `site.js` cảnh báo khi rời trang mà còn thay đổi chưa lưu (sẽ gắn vào trang thi ở GĐ7).
- Dùng bộ icon SVG sẵn có trong `UiIcons`, thêm các icon arrow-left, school, calendar, lock, unlock, inbox, upload, download. Không cài thư viện mới.

### Dữ liệu demo (khi `Seed:DemoData = true`)
- `instructor2` và `learner2`…`learner6` (mật khẩu demo như cũ).
- **THVP-K01** (10/10–14/12/2026, T2 + T5): đã kết thúc, tự khoá.
- **THVP-K02** (14/12/2026–31/03/2027, T2 + T5): đang học. GV là `instructor1`, có learner1–5.

## 2. Thay đổi theo từng thành viên

| Thành viên | Phạm vi | Thay đổi |
|---|---|---|
| M1 – identity-admin | Menu, layout, helper chung | `UiIcons.cs` (thêm icon và menu Lớp học), `ViText.cs` (nhãn audit, tên thứ), `VietnameseMessages.cs`, `site.js` (xác nhận theo nút, cảnh báo chưa lưu), `components.css` (nút điều hướng), `_AuthLayout.cshtml` (đổi nhãn) |
| M2 – question-bank | Môn học / chủ đề / câu hỏi | Chỉ đổi nhãn "Học phần" → "Môn học" trong các view Modules, Topics, QuestionBank, Questions, `CatalogServices.cs`, `CatalogViewModels.cs`, `ModulesController.cs` |
| M3 – practice-exam | Đề thi, luyện tập, **lớp học (mới)** | Toàn bộ chức năng lớp học (model, service, controller, view, migration, seed); đổi nhãn trong `ExamGenerationService.cs`, `ExamManagement/Form.cshtml`, `Practice/Index.cshtml` |
| M4 – practical-submission | Bài thực hành | Không sửa |
| M5 – progress-ai-analytics | Tiến độ, AI | Chỉ đổi nhãn trong `Progress/Index.cshtml` và `Instructor/Analytics/Index.cshtml` |

## 3. File mới / sửa
- **Mới:**
  - Models: `CourseClass`, `ClassSession`, `ClassEnrollment`, `EnrollmentRemovalRequest`.
  - `Data/Configurations/ClassConfiguration.cs`, `Data/ClassDemoSeeder.cs`, migration `20261219082605_AddClassesAndEnrollments`.
  - `Services/Interfaces/IClassServices.cs`, `Services/Implementations/ClassService.cs`, `ViewModels/Classes/ClassViewModels.cs`.
  - Controllers: `ClassManagementControllerBase.cs`, `Admin/ClassesController.cs` (kèm `RemovalRequestsController`), `Instructor/ClassesController.cs`, `MyClassesController.cs`.
  - Views: `Views/Shared/ClassManagement/*`, `Views/MyClasses/*`, `_NavButtons.cshtml`.
  - Helpers: `StatusBadges.cs`, `NavButtons.cs`.
  - Docs: `docs/ERD.md`.
- **Sửa:** `ApplicationDbContext.cs`, `DbInitializer.cs` (gọi seed lớp), `Program.cs` (đăng ký service) và các file đổi nhãn ở mục 2.

## 4. Kiểm thử (DB riêng `AIT_Claude_Test`, không đụng DB dev)
- `dotnet build`: 0 lỗi. Migration chỉ tạo 4 bảng mới, không sửa bảng cũ.
- Tạo lớp:
  - Khoảng ngày không đủ thì báo lỗi đúng.
  - Tạo lớp hợp lệ thì chuyển tới trang chi tiết (302 → Details) với đủ 15 buổi.
- Sửa buổi (đổi ngày, giờ, phòng, nội dung) đạt; giờ kết thúc trước giờ bắt đầu thì bị chặn. Sửa lớp và tạo lại TKB (12 buổi, T3 + T7) đạt.
- `instructor2` không thấy lớp của `instructor1` (danh sách rỗng, Details trả 404). GV gọi `/Admin/Classes/RemoveLearner` thì bị chuyển sang AccessDenied. HV vào `/Instructor/Classes` cũng bị chặn.
- Ghi danh:
  - GV thêm `learner6` vào K02 thành công.
  - Thêm vào K01 (đã khoá) thì báo "Lớp đang bị khoá".
- Đề xuất xoá:
  - GV gửi đề xuất thì hiện badge "chờ duyệt".
  - Admin từ chối mà không ghi chú thì bị chặn.
  - Admin duyệt thì HV bị xoá mềm và xuất hiện trong lịch sử xoá.
- Admin xoá trực tiếp:
  - Lý do "abc" bị chặn.
  - Lý do hợp lệ thì xoá được và vào lịch sử; `learner2` không còn thấy lớp (404).
- Khoá:
  - Khoá thủ công thì HV thấy "Đã khoá" kèm thông báo chỉ xem; chuyển về tự động thì "Đang học".
  - Khoá riêng HV thì HV thấy "Đã khoá".
- Nhật ký audit có đủ các mục: thêm HV, đổi trạng thái khoá lớp, khoá HV, đề xuất / duyệt / xoá.
- Smoke test các trang cũ (Admin Modules / Topics / QuestionBank / Exams / AiUsage, Instructor Exams / Questions, Learner / Practice / Examination / Progress) đều trả 200; log không có exception.

## 5. Còn lại / lưu ý
- Trạng thái "chỉ đọc khi lớp khoá" mới có service (`IClassAccessService`). Việc chặn bắt đầu thi và nộp bài theo lớp làm ở **GĐ6**, khi đề thi và bài thực hành được gắn vào lớp.
- Hai ngày trong ví dụ của đề (10/10–14/12/2026) chỉ đủ khoảng 10 buổi nếu học 1 buổi / tuần, nên TKB dùng nhiều thứ học trong tuần.
- Các thành viên khác: sau khi pull, chạy `dotnet ef database update` (hoặc chạy app, app tự migrate).
- Tiếp theo: **GĐ4** – quy trình duyệt đề thi (B5).
