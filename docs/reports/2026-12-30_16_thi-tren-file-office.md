# Thi MOS trực tiếp trên file Office

- Ngày: 30/12/2026
- Người thực hiện: nganpln23-cyber
- Nhánh: `integration/all-members` (báo cáo nằm trong cùng commit với code)

## Đã làm

- 3 đề Word, Excel, PowerPoint. Mỗi đề 5 dự án, 35 yêu cầu, 50 phút, đạt từ 700/1000.
- Học viên vào **Thi trên file Office** (`/OfficeExam`), tải file từng dự án, làm trong Office, lưu rồi tải lên. Có thể tải lên lại, lần cuối được chấm.
- Máy chủ giữ giờ thi. Hết giờ thì chấm các file đã tải lên, kể cả khi học viên đã đóng trang.
- Kết quả gồm điểm, số yêu cầu đúng theo nhóm kỹ năng và cách làm của từng yêu cầu chưa đúng.
- Giảng viên xem kết quả và file của học viên lớp mình, Admin xem tất cả: mục **Kết quả thi file Office**.

Điểm bằng số yêu cầu đúng quy ra thang 1000, không phải cách tính điểm chính thức của MOS. Đề tự soạn, không phải đề thi thật.

## Database

Có migration mới `AddOfficeExams`: thêm 2 bảng `OfficeExamAttempts`, `OfficeExamFiles`, không sửa bảng cũ. App tự chạy migration khi khởi động.

## Cách thêm hoặc sửa đề

- Yêu cầu và cách chấm: `OfficeExams/WordExam.cs`, `ExcelExam.cs`, `PowerPointExam.cs`. File đề: `Data/Mos/Projects/`.
- Mỗi yêu cầu cần một file làm đúng trong `AppliedInformaticsTraining.Tests/OfficeExamSolutions/`; test kiểm tra file đề được 0 yêu cầu và file làm đúng được đủ 7.
- File học viên nộp nằm ở `App_Data/uploads/office-exams`, không truy cập trực tiếp được từ web.

## Thay đổi theo từng thành viên

| Thành viên | Thay đổi |
|---|---|
| 1 - Identity, Admin | Thêm mục Kết quả thi file Office cho Admin |
| 2 - Ngân hàng câu hỏi | Không sửa |
| 3 - Luyện tập, thi | Thêm chế độ thi trên file Office; dịch vụ nền chấm bài hết giờ chạy thêm cho chế độ này |
| 4 - Thực hành | Không sửa |
| 5 - Tiến độ, AI | Không sửa |
| Chung | Thêm mục menu, 2 DbSet, 1 migration |

## Kiểm tra

- 15 file đề: không yêu cầu nào được tính đúng khi chưa làm. 15 file làm đúng: đủ 105 yêu cầu.
- Chạy app trên database trống và trên database tạo từ bản trước rồi nâng cấp: dữ liệu cũ giữ nguyên.
- Thi thử cả 3 đề trên trình duyệt bằng learner1, xem kết quả bằng admin và instructor1.
- Test tự động: 252/263 đạt, 7 bỏ qua, 4 lỗi. TC-SEC-007, TC-PB-016, TC-EXCFG-005 đã lỗi từ trước. TC-EXM-004 lúc đạt lúc lỗi, chạy lại 3 lần đều đạt.
- **Chưa kiểm tra bằng Microsoft Office thật.** File làm đúng dùng để thử được tạo bằng chương trình theo định dạng của Office.

## Còn lại

- Làm thử từng đề bằng Word, Excel, PowerPoint thật để xác nhận cách chấm.
- Tệp đề bài cho kho bài thực hành.
