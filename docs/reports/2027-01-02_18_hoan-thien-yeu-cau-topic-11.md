# Hoàn thiện các yêu cầu còn thiếu của Topic 11

- Ngày: 02/01/2027
- Người thực hiện: nganpln23-cyber
- Nhánh: `claude/project-thread-4hd2uv`, báo cáo nằm trong cùng commit với code

## Đã làm

| Mã | Nội dung |
|---|---|
| B04 | Giới hạn thời gian bài thực hành (đồng hồ tính trên máy chủ, GV cho làm lại được); file đề cho 150 bài mẫu |
| B09 | Tìm từ khoá, lọc, phân trang ở trang tiến độ, lịch sử hoạt động, lịch sử thi |
| Q01 | Admin tạo câu hỏi mới |
| A03 | Tự kiểm file Word, PowerPoint, Excel theo từng tiêu chí GV chọn |
| A05 | Thời gian mỗi câu khi thi, tỉ lệ đạt theo lớp và môn, bảng nhiệt học viên × chủ đề |
| A06 | Điểm, 12 huy hiệu, xếp hạng cùng lớp, kế hoạch học theo ngày thi, nhắc nhở |
| A07 | Phiếu điểm và chứng nhận PDF; xuất ngân hàng câu hỏi, kết quả thi, báo cáo lớp ra Excel; nhập câu hỏi từ Excel |
| B10 | Sửa theo Lighthouse: tương phản chữ, nhãn cho ô chọn, phông chữ tự phục vụ, mô tả trang. Khối nội dung rất dài không còn bị ẩn trên điện thoại |

Migration mới: `AddTimeLimitsAndStudyPlan` (bảng `PracticalStarts`, `StudyPlans`, `StudyPlanItems`; cột `TimeLimitMinutes`, `CheckRule`, `TimeSpentSeconds`). App tự áp dụng khi khởi động.

Thư viện mới: PDFsharp 6.2.4 (giấy phép MIT). Phông nhúng: Be Vietnam Pro, Montserrat (SIL OFL).

## Thay đổi theo từng thành viên

| Thành viên | Thay đổi |
|---|---|
| 1 - Identity, Admin | Không sửa |
| 2 - Ngân hàng câu hỏi | Admin tạo câu hỏi, nhập và xuất Excel |
| 3 - Luyện tập, thi | Ghi thời gian từng câu, phiếu điểm, chứng nhận, xuất kết quả thi, tìm trong lịch sử thi |
| 4 - Thực hành | Giới hạn thời gian, file đề 150 bài, tự kiểm file Office theo tiêu chí |
| 5 - Tiến độ, AI | Tìm và lọc tiến độ, thống kê mới, báo cáo Excel, điểm, huy hiệu, kế hoạch học, nhắc nhở |
| Chung | Layout, CSS, `Program.cs`, `ApplicationDbContext`, migration, `appsettings.Example.json` |

## Kiểm tra

- 297 test: 290 đạt, 4 bỏ qua, 3 lỗi đã biết từ trước (TC-SEC-007, TC-PB-016, TC-EXCFG-005).
- Lighthouse chạy trên bản web cục bộ, 10 trang, điện thoại và máy tính: hiệu năng 97-100, khả năng tiếp cận 96-100, thực hành tốt 100, SEO 100.

## Hồ sơ nộp bài

Các file này nằm trong thư mục tài liệu của nhóm, không đưa vào repo.

- Báo cáo v6: 58 trang, thêm ý nghĩa đề tài, kiến trúc và cấu trúc thư mục, hướng dẫn cài đặt, đoạn code, phần dùng AI, sơ đồ cho các bảng mới.
- Slide PowerPoint: 17 slide kèm ghi chú người nói.
- File .sql xuất lại từ SQL Server (49 bảng, 2.555 dòng), đã chạy thử cả hai cách. Bản zip v3 đã build thử.
- `docs/REQUIREMENTS.md`: cập nhật trạng thái D01-D03, R02, R04, R05, R07-R09.

## Còn lại

- Thử tự kiểm với file lưu từ Microsoft Office thật.
- Cả nhóm đọc lại mục 3.7 (dùng AI) của báo cáo và tập thuyết trình.
