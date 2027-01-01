# Ghi yêu cầu đề bài vào repo và tự chạy test

- Ngày: 02/01/2027
- Người thực hiện: nganpln23-cyber
- Nhánh: báo cáo nằm trong cùng commit với code

## Đã làm

- `docs/REQUIREMENTS.md`: nguyên văn yêu cầu chung, Topic 11, cấu trúc báo cáo, thang điểm; kèm trạng thái và test của từng yêu cầu.
- `CLAUDE.md` tự nạp file trên ở mỗi phiên và bắt buộc: đối chiếu yêu cầu, thêm test, chạy test, cập nhật trạng thái.
- `tools/test.sh`: chạy tất cả hoặc theo module; chỉ báo lỗi khi có lỗi mới ngoài `docs/known-failures.txt`.
- `.github/workflows/tests.yml`: GitHub chạy lại toàn bộ test ở mỗi lần push.
- `RequirementTraceTests`: kiểm tra bảng yêu cầu khớp với các test đang có.
- TC-EXM-004 lúc đạt lúc lỗi: câu đầu có hai đáp án đúng thì lưu 2 dòng, test lại đòi đúng 1. Đã sửa test, vẫn kiểm tra không có gì được lưu sau khi hết giờ.

## Kết quả đối chiếu

| Nhóm | Đạt | Một phần | Chưa |
|---|---|---|---|
| Basic (10) | 8 | 2 (B04, B09) | 0 |
| Advanced (8) | 4 | 4 (A03, A05, A06, A07) | 0 |
| Phân quyền (3) | 2 | 1 (Q01) | 0 |
| Kỹ thuật và chức năng tối thiểu (10) | 10 | 0 | 0 |

## Thay đổi theo từng thành viên

| Thành viên | Thay đổi |
|---|---|
| 1 - Identity, Admin | Không sửa |
| 2 - Ngân hàng câu hỏi | Không sửa |
| 3 - Luyện tập, thi | Sửa test TC-EXM-004, không sửa code ứng dụng |
| 4 - Thực hành | Không sửa |
| 5 - Tiến độ, AI | Không sửa |
| Chung | Các file nêu trên |

## Kiểm tra

272 test: 262 đạt, 7 bỏ qua, 3 lỗi đã biết từ trước (TC-SEC-007, TC-PB-016, TC-EXCFG-005).

## Còn lại

Các dòng "Một phần" và "Chưa" trong `docs/REQUIREMENTS.md`.
