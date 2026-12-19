# Báo cáo 05 – Quyền truy cập theo lớp cho đề thi và thống kê, tài liệu nghiệp vụ (GĐ6)

- **Ngày:** 19/12/2026
- **Người thực hiện:** nganpln23-cyber (máy Thành viên 3)
- **Nhánh:** `integration/all-members`
- **Commit:** `feat(access): class-scoped exams for learners, read-only when locked, instructor analytics scoped to own classes; docs: NGHIEP_VU`
- **Yêu cầu gốc:** B2 (HV gắn với lớp, GV chỉ phụ trách lớp mình), B7 (lớp / HV bị khoá thì chỉ xem), PHẦN D (`NGHIEP_VU.md`)

## 1. Đã làm

### Đề thi phía học viên (`ExaminationService`)

| Tình huống | Trước | Sau (kiểm tra ở service) |
|---|---|---|
| Danh sách đề | Mọi đề đã phát hành | Chỉ đề phát hành cho lớp HV đang học (ghi danh chưa bị xoá); thẻ đề ghi rõ lớp |
| Mở chi tiết / bắt đầu đề của lớp khác | Được | 404 / "Đề thi này không khả dụng" |
| Lớp đã khoá hoặc HV bị khoá | Làm bài bình thường | Thẻ đề có badge "Chỉ xem"; không bắt đầu, không làm tiếp được; trang chi tiết hiện thông báo khoá |
| Lưu đáp án khi đang làm mà lớp bị khoá | – | Từ chối lưu, trả thông báo khoá |
| Nộp bài khi lớp bị khoá giữa chừng | – | Chỉ chấm các câu đã lưu trước khi khoá, bỏ qua đáp án mới gửi lên |
| Xem lịch sử, kết quả của mình | Được | Vẫn được, kể cả khi lớp đã khoá (dữ liệu giữ nguyên) |

- Action `Save` / `TabHidden` trả 400 khi body JSON hỏng. Trước đây trường hợp này gây NullReferenceException (lỗi 500).

### Thống kê của GV (M5)
- `AnalyticsFilter` có thêm `ClassId` (lọc theo lớp) và `ScopeInstructorId`. Trường `ScopeInstructorId` do server gán, không nhận từ request (`[BindNever]`).
- Controller luôn gán phạm vi là GV đang đăng nhập. Số liệu, bảng học viên và file CSV xuất ra chỉ gồm HV đang học các lớp của GV đó. Dropdown "Lớp" chỉ liệt kê lớp của GV.

### Tài liệu
- **`docs/NGHIEP_VU.md` (mới):**
  - Sơ đồ trạng thái và sơ đồ tuần tự của quy trình duyệt đề (B5).
  - Sơ đồ khoá lớp / khoá HV và luồng xoá mềm HV (B7).
  - Luồng mở đáp án tham khảo (B6).
  - Bảng phân quyền Admin / GV / HV cho từng chức năng.

## 2. Thay đổi theo từng thành viên

| Thành viên | Thay đổi |
|---|---|
| M1 – identity-admin | Không sửa |
| M2 – question-bank | Không sửa |
| M3 – practice-exam | `ExaminationService` (lọc theo lớp, chặn bắt đầu / lưu khi bị khoá, nộp khi bị khoá), `ExamCardViewModel` (+`IsReadOnly`, `ClassCodes`), view `Examination/Index`, `Examination/Details`, `ExaminationController` (chặn body null) |
| M4 – practical-submission | Không sửa (đã làm quyền theo lớp ở GĐ5) |
| M5 – progress-ai-analytics | `AnalyticsFilter` (+`ClassId`, `ScopeInstructorId`), `AnalyticsService` (lọc HV theo lớp của GV, đếm "hoàn thành chủ đề" theo phạm vi, danh sách lớp), `AnalyticsController` (gán phạm vi), view Analytics (dropdown lớp, link xuất CSV có `ClassId`) |

## 3. Kiểm thử (DB riêng `AIT_Claude_Test`)

- Build: 0 lỗi. Không có migration mới.
- learner1 (lớp K02) thấy đề "Office fundamentals - mock exam", có dòng "Lớp: THVP-K02" và nút "Bắt đầu".
- learner6 (không thuộc lớp nào):
  - Danh sách hiện "Chưa có đề thi nào được phát hành cho lớp của bạn".
  - Chi tiết đề → 404. POST Start → bị chặn, không tạo lượt làm nào (đã đếm trong DB = 0).
- Khoá learner1 trong K02 khi đang làm dở:
  - Danh sách có "Chỉ xem" / "Lớp đã khoá"; trang chi tiết có thông báo khoá.
  - Lưu đáp án → `ok:false` kèm thông báo khoá. Bắt đầu lượt mới → bị chặn.
  - Nộp → được chấm theo các câu đã lưu.
  - Trang lịch sử và kết quả vẫn trả 200.
  - Mở khoá → lưu đáp án lại được (`ok:true`).
- Gửi body JSON hỏng tới `Save` → 400 (trước đây 500).
- Thống kê:
  - instructor1 thấy dropdown K02, K01 và 1 học viên trong file CSV.
  - instructor2 (không dạy lớp nào) thấy 0 lớp, 0 học viên.
  - Xuất CSV theo `ClassId` → 200 `text/csv`.
- Các trang cũ (học viên, Admin, GV) đều trả 200. Log không có exception.

## 4. Còn lại / lưu ý

- Đề phát hành **trước** khi có lớp (dữ liệu cũ, không gắn lớp nào) sẽ không hiện với HV. Admin vào chi tiết đề → "Phát hành" để chọn lớp. Seed demo đã gắn đề mẫu vào K02.
- "Ôn lý thuyết" (luyện tập trắc nghiệm tự do, M3) vẫn mở cho mọi HV vì đây là tự học, không phải bài được giao. Nếu muốn giới hạn theo lớp thì cần quyết định thêm.
- Trang tổng quan GV (`/Instructor`) vẫn là trang chờ của nhóm, chưa có số liệu.
- GĐ7 tiếp theo: nút Tiếp / Quay lại thống nhất trên các trang làm bài / chi tiết, cảnh báo khi rời trang thi chưa lưu, danh sách đã làm / chưa làm cuối cùng.
