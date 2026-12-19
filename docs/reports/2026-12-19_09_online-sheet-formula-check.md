# Báo cáo GĐ10 – Bảng tính kiểu Excel trên web và tự chấm công thức (ClosedXML)

- Ngày: 2026-12-19
- Người thực hiện: nganpln23-cyber
- Nhánh: integration/all-members

## Thay đổi theo từng thành viên

| Thành viên | Thay đổi |
|---|---|
| M1 identity-admin | Không sửa |
| M2 question-bank | Không sửa |
| M3 practice-exam | Không sửa |
| M4 practical-submission | Bài Excel có bảng tính trên web: học viên gõ dữ liệu và công thức như Excel, bấm "Tự kiểm tra" trước khi nộp. Tiêu chí chấm có thêm ô cần kiểm tra, công thức mong đợi và giá trị mong đợi. Trang chấm tự kiểm tra bảng tính trên web hoặc tệp `.xlsx` tải lên và điền sẵn điểm. Có tải bảng tính về dạng `.xlsx`. |
| M5 progress-ai-analytics | Không sửa |

## Thư viện (đã duyệt: dùng thư viện mã nguồn mở)

| Thư viện | Giấy phép | Dùng cho |
|---|---|---|
| ClosedXML 0.105.1 (NuGet) | MIT | Đọc `.xlsx`, tính công thức, xuất `.xlsx` |
| Jspreadsheet CE 4.13.4 + jSuites 4.17.7 (`wwwroot/lib/jspreadsheet`) | MIT | Bảng tính trên trình duyệt |

EPPlus không dùng vì từ bản 5 phải có license (Polyform Noncommercial hoặc trả phí).

## So khớp công thức (`Helpers/ExcelChecker.cs`)

ClosedXML tự tính được công thức, nên ngoài so chuỗi công thức còn kiểm tra được cả giá trị:

- `NormalizeFormula`:
  - Bỏ dấu `=` ở đầu, dấu cách, dấu `$`.
  - Đổi `;` thành `,` (Excel tiếng Việt).
  - Viết hoa toàn bộ, trừ phần chuỗi `"..."`.
  - Ví dụ: `=sum( $C$2 : E2 )` khớp với `SUM(C2:E2)`.
- Tiêu chí có thể khai báo nhiều cách viết đúng, cách nhau bằng `||`, ví dụ `=SUM(C2:E2)||=C2+D2+E2`.
- Giá trị:
  - Số được so với sai số 0.005.
  - Chữ được so không phân biệt hoa thường.
  - Ô kiểu ngày và giờ được quy về số trước khi so.
- Ô có thể ghi kèm tên trang tính, ví dụ `Sheet1!E2`.
- API tự kiểm tra của học viên chỉ trả về Đạt / Chưa đạt kèm gợi ý, không lộ công thức hay giá trị đáp án.
- Giới hạn: 200 dòng × 30 cột, mỗi ô tối đa 1000 ký tự.

## Dữ liệu
- Migration `AddExcelAutoCheckAndOnlineSheet`:
  - `GradingChecklists`: thêm `CheckCell`, `ExpectedFormula`, `ExpectedValue`.
  - `PracticalExercises`: thêm `SheetTemplate`.
  - `PracticalSubmissions`: thêm `SheetContent`; ràng buộc `HasAnswer` tính cả bảng tính.
- Seed `SeedExcelAutoChecksAsync`: E01 (SUM / AVERAGE / ROUND) và E04 (IF lồng) có bảng tính mẫu và tiêu chí tự kiểm tra. Bước này cũng nâng cấp được DB đã seed trước đó.

## Kiểm thử (DB test)
- Tự kiểm tra:
  - Bài đúng (chữ thường, có `$` và dấu cách, dùng `;`, viết `=C3+D3+E3`): đạt 3/3.
  - Bài sai (gõ số thay công thức, dùng sai hàm): 0/3, kèm lý do từng tiêu chí.
- Phân quyền và giới hạn:
  - learner6 gọi API tự kiểm tra: 404.
  - Gọi cho bài Word: 404.
  - Quá 200 dòng: bị từ chối.
- Chấm bài:
  - Nộp bảng tính E01: trang chấm hiện "Đạt 2/3". Thiếu ROUND nên tiêu chí làm tròn trượt, đúng yêu cầu. Điểm điền sẵn 3.5 / 3.5 / 0.
  - Nộp E04 bằng tệp `.xlsx` tải lên (không làm trên web): ClosedXML đọc tệp và chấm 3/3, tiếng Việt có dấu đúng.
- Tải `.xlsx`:
  - GV (`SubmissionSheet`) và học viên (`MySheet`) tải được tệp `.xlsx` hợp lệ.
  - instructor2 và learner6 bị chặn (404).
- Form GV:
  - Lưu được ô, công thức và mẫu bảng tính; `$f$2` được chuẩn hoá thành `F2`.
  - Ô `ZZZZ1` bị báo lỗi.
- Trình duyệt (Edge headless): bảng tính tính đúng SUM, AVERAGE, IF, MAX, ROUND; khi nộp giữ nguyên công thức.
- Không có lỗi trong log.

## Hạn chế đã biết
- Bộ tính công thức trên trình duyệt của Jspreadsheet CE tính sai COUNTIF với điều kiện dạng `">7"`. Điểm chấm luôn do ClosedXML trên server tính nên không bị ảnh hưởng.
- Nút "Tự kiểm tra" chưa được bấm thử trên trình duyệt thật có đăng nhập. API của nút đã được test bằng curl.

## Còn lại
- GĐ11: bài học hoặc slide lý thuyết có ảnh.
- GĐ12: flashcard, ghép cặp, điền khuyết, đúng/sai, sắp xếp, thi nhanh có xếp hạng.
