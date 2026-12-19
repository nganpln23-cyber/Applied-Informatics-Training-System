# Báo cáo 06 – Nút điều hướng, cảnh báo rời trang thi (GĐ7) và danh sách tổng kết

- **Ngày:** 19/12/2026
- **Người thực hiện:** nganpln23-cyber (máy Thành viên 3)
- **Nhánh:** `integration/all-members`
- **Commit:** `feat(ui): consistent back/next arrows on exam and practice pages, leave-exam warning; docs: final checklist`
- **Yêu cầu gốc:** PHẦN C (nút Tiếp / Quay lại, cảnh báo khi Back lúc đang thi, badge trạng thái), PHẦN D (danh sách đã làm / chưa làm)

## 1. Đã làm trong GĐ7

- **Thanh "Quay lại / Tiếp theo" (`_NavButtons`)** đã có thêm ở các trang:
  - Trang làm bài thi (`Examination/Take`): nút "Danh sách đề thi", có cảnh báo khi rời trang.
  - Chi tiết đề thi.
  - Kết quả bài thi: Quay lại "Bài thi của tôi", Tiếp theo "Thông tin đề thi".
  - Phiên luyện tập lý thuyết (`Practice/Session`).
  - Các trang đã có từ GĐ2–GĐ5: chi tiết lớp (HV / GV / Admin), soạn / duyệt / giao đề thi, đề luyện tập, ngân hàng thực hành, chi tiết bài thực hành của HV.
- **Nút chuyển câu** "Câu trước / Câu sau" (trang thi) và "Câu trước / Câu tiếp theo / Hoàn thành" (trang luyện tập):
  - Có mũi tên trái / phải, chữ và tooltip.
  - Cùng vị trí: lùi bên trái, tiến bên phải.
  - Thêm CSS `.btn-nav[hidden]` để nút "Câu tiếp theo" vẫn ẩn đúng lúc.
- **Cảnh báo khi Quay lại lúc đang thi:**
  - `exam.js` cung cấp `window.aitHasUnsaved` (đúng khi chưa nộp bài) kèm câu cảnh báo riêng: đồng hồ vẫn chạy, câu đã chọn sẽ được lưu, hết giờ thì tự nộp.
  - `site.js` hỏi xác nhận bằng câu đó. Nếu người dùng đồng ý thì đặt `aitLeaveConfirmed`, để cảnh báo `beforeunload` của trang thi không hỏi lần hai.
  - Đóng tab hoặc tải lại trang thì vẫn có cảnh báo của trình duyệt như trước.
- Sửa chữ tiếng Anh sót "submitted" ở trang kết quả thành "nộp lúc".
- **Sửa lỗi nhập số thập phân** (phát hiện khi kiểm thử chấm bài):
  - Máy chủ chạy culture vi-VN, nên giá trị có dấu chấm do ô `type="number"` gửi lên ("2.5") bị đọc sai hoặc bị từ chối. Hậu quả: GV không cho được điểm lẻ khi chấm, không nhập được điểm tối đa lẻ hoặc điểm đạt (`PassScore`) lẻ của đề thi.
  - Thêm `FlexibleDecimalModelBinder` cho decimal / double / float: nhận cả "2.5" lẫn "2,5", không đổi cách hiển thị số.
  - Đã thử: "2.5", "1.25", "0.5", "2,25" lưu đúng. Giá trị vượt khung ("3", "9.5") vẫn bị chặn, "abc" bị từ chối.

### Kiểm thử
- Build 0 lỗi.
- Các trang Details / Take / Result / History / Practice session đều trả 200. Trang Take có nút Quay lại với `data-warn-unsaved="true"` và các nút "Câu sau" có mũi tên.
- Log không có exception.
- Phần hỏi xác nhận bằng JavaScript mới được kiểm tra qua mã nguồn và HTML trả về, **chưa bấm thử trên trình duyệt thật**.

## 2. Thay đổi theo từng thành viên (GĐ7)

| Thành viên | Thay đổi |
|---|---|
| M1 – identity-admin | `site.js` (thông điệp cảnh báo theo trang, cờ đã xác nhận rời trang), `components.css` (`.btn-nav[hidden]`), `Program.cs` + `Helpers/FlexibleDecimalModelBinder.cs` (mới, dùng chung cho mọi form) |
| M2 – question-bank | Không sửa |
| M3 – practice-exam | View `Examination/Take`, `Details`, `Result`, `Practice/Session`; `exam.js` |
| M4 – practical-submission | Không sửa |
| M5 – progress-ai-analytics | Không sửa |

## 3. Danh sách tổng kết theo yêu cầu

| Mục | Trạng thái | Ghi chú / nơi hiện thực |
|---|---|---|
| **A** – Báo cáo AI API | ✔ Đã làm | `docs/AI_API_REPORT.md`, có link nguồn và ngày tra cứu 19/12/2026. Hai chỗ ghi rõ **"chưa xác minh"**: giới hạn free tier Gemini cho model văn bản, và 800 lượt/buổi có vượt RPD hay không, vì trang chính thức không ghi số. Không có key hardcode; key đọc từ User Secrets / biến môi trường. Có thể chọn nhà cung cấp (Anthropic / Gemini) qua cấu hình |
| **B1** – Vai trò Admin / GV / HV | ✔ | Identity roles; chặn ở controller (`[Authorize]`, area convention) và kiểm tra lại trong service |
| **B2** – Môn học, chủ đề, lớp, GV, ghi danh, TKB, ERD | ✔ | 1 môn – n chủ đề, 1 môn – n lớp, mỗi lớp đúng 1 GV, ghi danh HV. TKB tự sinh 15 buổi theo thứ trong tuần và sửa được. Có ngày bắt đầu / kết thúc. `docs/ERD.md` |
| **B3** – Ngân hàng câu hỏi trắc nghiệm có hình | ✔ (có sẵn của M2) | Không đổi |
| **B3** – Ngân hàng thực hành Word / PPT / Excel, seed 50 + 50 + 50 | ✔ | `OfficeApp`, trang Ngân hàng, `PracticalBankSeeder` (150 bài, checklist, gợi ý giải; không có file đính kèm, theo phương án đã duyệt) |
| **B4** – Đề thi từ ngân hàng: thủ công / ngẫu nhiên | ✔ | Chế độ Random (ma trận) / Manual (chọn câu) |
| **B4** – Đề luyện tập từ ngân hàng thực hành | ✔ | `PracticeSets`, giao cho lớp |
| **B4** – Admin "Upload đề" | ✔ | Đề kèm tệp PDF / DOCX, kiểm tra magic bytes, tải về qua action có kiểm tra quyền |
| **B5** – Quy trình duyệt đề (2 cách, duyệt thay, trạng thái, lý do, gửi lại, không tự duyệt, lịch sử) | ✔ | `ExamReviewHistory`, sơ đồ trong `docs/NGHIEP_VU.md` |
| **B6** – Đáp án tham khảo chỉ HV của lớp tải được, mở theo thời điểm cấu hình, không link công khai | ✔ | Chế độ mở theo lượt giao (ngay / sau hạn / sau chấm / từ ngày / không mở); file trong App_Data; kiểm tra quyền mỗi lượt tải |
| **B7** – Khoá: tự khoá sau ngày kết thúc, Admin khoá / mở tay, giữ dữ liệu, HV chỉ xem | ✔ | Khoá theo lớp và theo HV. Server chặn bắt đầu thi, lưu đáp án và nộp bài thực hành |
| **B7** – Xoá HV thêm nhầm: chỉ Admin, GV đề xuất, Admin duyệt, xoá mềm, log, xác nhận | ✔ | `EnrollmentRemovalRequest`, `IsDeleted` + người xoá + lý do, nhật ký hệ thống |
| **C** – Nút Next / Back có mũi tên, chữ, tooltip, vị trí thống nhất | ✔ | `_NavButtons` + nút chuyển câu (xem mục 1) |
| **C** – Cảnh báo Back khi đang thi | ✔ (chưa bấm thử trên trình duyệt) | `exam.js` + `site.js` |
| **C** – Badge màu trạng thái đề thi và khoá lớp | ✔ | `StatusBadges` (đề thi, khoá lớp, khoá HV, đề xuất); trang lớp của HV cũng có badge "Đã khoá" / "Đang học" |
| **D** – Code chạy được, migration, seed | ✔ | 4 migration mới (lớp, duyệt đề, đề luyện tập + `OfficeApp`, …), đã chạy được trên DB trắng và DB cũ |
| **D** – `AI_API_REPORT.md`, `ERD.md`, `NGHIEP_VU.md` | ✔ | Thư mục `docs/` |

### Chưa làm / giới hạn còn lại
1. **Admin chưa có màn hình sửa từng bài thực hành.** CRUD bài nằm ở khu GV (thiết kế của M4); Admin xem được ngân hàng và dùng bài để tạo đề luyện tập.
2. **Đề phát hành trước khi có lớp** (dữ liệu cũ, không gắn lớp) sẽ không hiện với HV. Admin cần vào "Phát hành" để chọn lớp.
3. **"Ôn lý thuyết"** (luyện tập trắc nghiệm tự do) chưa giới hạn theo lớp, vì là phần tự học. Cần nhóm quyết định nếu muốn giới hạn.
4. Trang "Bài nộp" theo bài của M4 vẫn chỉ dành cho người tạo bài. GV lớp chấm qua trang "Tiến độ" của đề luyện tập.
5. **Trang tổng quan GV** (`/Instructor`) vẫn là trang chờ của nhóm, chưa có số liệu.
6. Hai số liệu giá AI ghi "chưa xác minh" (xem dòng A).
7. Các hộp thoại xác nhận bằng JavaScript chưa được bấm thử trên trình duyệt thật; mới kiểm tra qua HTML trả về và mã nguồn.
