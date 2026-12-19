# Báo cáo GĐ8 – Ôn lý thuyết theo lớp, Admin quản lý bài thực hành, Tổng quan giảng viên

- Ngày: 2026-12-19
- Người thực hiện: nganpln23-cyber
- Nhánh: integration/all-members

## Thay đổi theo từng thành viên

| Thành viên | Thay đổi |
|---|---|
| M1 identity-admin | Menu Admin: thêm "Bài thực hành" |
| M2 question-bank | Không sửa |
| M3 practice-exam | `PracticeService`: "Ôn lý thuyết" chỉ gồm môn của lớp học viên đang học (lớp và ghi danh chưa khoá), chặn cả API `/Practice/Check` |
| M4 practical-submission | `PracticalExercisesController` có cờ `IsAdmin`; Admin (`/Admin/PracticalExercises`) xem, thêm, sửa, xoá mọi bài và chấm mọi bài nộp; danh sách có lọc theo ứng dụng, phân trang, cột người tạo; không cho xoá bài đang nằm trong đề luyện tập |
| M5 progress-ai-analytics | Trang `/Instructor` có số liệu thật: lớp, học viên, bài chờ chấm, đề cần duyệt, lịch 7 ngày tới, học viên dưới ngưỡng, đề luyện tập sắp hết hạn |

## Kiểm thử (DB test AIT_Claude_Test)
- learner1 (lớp K02 – Word) chỉ thấy môn Word; chủ đề Excel trả về 0 câu; gọi Check với câu của môn khác bị từ chối. learner6 (không lớp) thấy thông báo chưa thuộc lớp nào.
- Admin: danh sách, lọc, Sửa, Tạo, Bài nộp, Chấm đều trả 200; tạo rồi xoá bài thành công; xoá bài có bài nộp hoặc nằm trong đề bị chặn.
- instructor1 vào `/Admin/PracticalExercises` và admin vào `/Instructor/PracticalExercises` đều bị chặn (AccessDenied); instructor1 sửa bài của admin trả 404.
- Tổng quan: instructor1 thấy 2 lớp, 12 câu hỏi; instructor2 thấy toàn 0. Không có lỗi trong log.

## Còn lại
- GĐ9: nộp PDF hoặc soạn trực tuyến kèm ảnh (Quill).
- GĐ10: bảng tính trên web (Jspreadsheet CE) và chấm công thức tự động bằng ClosedXML (MIT) theo yêu cầu bổ sung.
- GĐ11: bài học hoặc slide lý thuyết có ảnh.
- GĐ12: flashcard, ghép cặp, điền khuyết, đúng/sai, sắp xếp, thi nhanh có xếp hạng.
