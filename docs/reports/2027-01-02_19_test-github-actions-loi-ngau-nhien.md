# Test trên GitHub Actions báo lỗi ngẫu nhiên

- Ngày: 02/01/2027
- Người thực hiện: nganpln23-cyber
- Nhánh: `claude/project-thread-4hd2uv`, báo cáo nằm trong cùng commit với code

## Chuyện gì đã xảy ra

Commit `189f780` chạy đạt ở nhánh `claude/project-thread-4hd2uv`, nhưng lượt chạy của `integration/all-members` lỗi 1 test: `TC_PROG_008_LearnerWithoutData` (B09).
Log không in lý do. Chạy lặp lại 215 lần trên máy khác không tái hiện được, nên **chưa xác định chắc chắn nguyên nhân**.

Một điểm yếu có thật trong test: nó tìm chữ "NaN" trong cả trang, kể cả mã chống giả mạo (antiforgery token) là chuỗi ngẫu nhiên, nên có thể trùng tình cờ (ước tính khoảng 0,3% mỗi lần chạy).

## Đã sửa

- `TC_PROG_008`: bỏ mã ngẫu nhiên khỏi trang trước khi tìm "NaN", "∞", "Infinity". Các điều kiện kiểm tra giữ nguyên.
- `tools/test.sh`: in lý do của mỗi lỗi mới, để lần sau đọc được ngay trong log GitHub.

File sửa: `AppliedInformaticsTraining.Tests/Infrastructure/AppClient.cs`, `AppliedInformaticsTraining.Tests/Integration/M15_M16_ProgressAiTests.cs`, `tools/test.sh`.

## Thay đổi theo từng thành viên

| Thành viên | Thay đổi |
|---|---|
| 1, 2, 3, 4 | Không sửa |
| 5 - Tiến độ, AI | Test `TC_PROG_008` |
| Chung | `tools/test.sh`; code ứng dụng không đổi |

## Kiểm tra

- 297 test: 290 đạt, 4 bỏ qua, 3 lỗi đã biết từ trước (TC-SEC-007, TC-PB-016, TC-EXCFG-005).

## Còn lại

- Nếu `TC_PROG_008` lỗi lại, đọc lý do trong log rồi sửa tiếp.
