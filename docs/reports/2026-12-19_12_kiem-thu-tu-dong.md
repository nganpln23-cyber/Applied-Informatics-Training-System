# Báo cáo – Bộ kiểm thử tự động theo TEST_CASES.md

- Ngày: 2026-12-19
- Người thực hiện: nganpln23-cyber
- Nhánh: `integration/all-members`; mã ứng dụng được kiểm thử ở commit `2769f19` (GĐ12). Commit của bộ test: `ebf3fb4`.
- Kết quả chi tiết: [docs/TEST_REPORT.md](../TEST_REPORT.md); danh sách lỗi: [docs/BUGS.md](../BUGS.md); bộ test case: [docs/TEST_CASES.md](../TEST_CASES.md)

## Thay đổi theo từng thành viên

Không sửa mã ứng dụng của thành viên nào (quy tắc kiểm thử: chỉ ghi bug, sửa khi nhóm yêu cầu). Cột dưới đây ghi phần được kiểm thử và lỗi tìm thấy.

| Thành viên | Thay đổi | Kết quả kiểm thử |
|---|---|---|
| M1 identity-admin | Không sửa | M01–M05, M13, M14: 71 TC, 67 Pass, 2 Fail, 1 Blocked (thời gian), 1 Not run. Lỗi: BUG-001 cookie cũ vẫn dùng được sau đăng xuất, BUG-002 chi tiết môn không liệt kê lớp, BUG-011 mật khẩu demo trong `appsettings.Development.json` |
| M2 question-bank | Không sửa | M06: 17 TC, 15 Pass. Lỗi: BUG-003 phương án trùng vẫn lưu, BUG-004 Admin không sửa được câu của GV |
| M3 practice-exam | Không sửa | M07–M10: 52 TC, 46 Pass, 2 Blocked (thời gian), 1 Cần xác nhận. Lỗi: BUG-005 GV không phát hành được đề cho lớp mình (làm E2E-001 dừng ở bước 3), BUG-006 duyệt/từ chối đồng thời, BUG-007 log chuyển tab / kết nối lại |
| M4 practical-submission | Không sửa | M11, M12: 29 TC, 23 Pass, 3 Blocked, 1 Cần xác nhận. Lỗi: BUG-008 (High) file đề bài tải được khi không có quyền, BUG-009 nhận sai định dạng file, BUG-012 chấm lại không lưu điểm cũ |
| M5 progress-ai-analytics | Không sửa | M15–M17, M19, M20: 39 TC, 30 Pass. Lỗi: BUG-010 (High) gọi được AI trong lúc thi, BUG-013 hai link "Quay lại" thiếu icon |
| Chung | Thêm project `AppliedInformaticsTraining.Tests` vào solution | M18 bảo mật chung: 11 TC, 8 Pass (BUG-007, BUG-011, BUG-012). BUG-014: code dùng `DateTime.Now/UtcNow/Today` trực tiếp nên 6 TC thời gian bị Blocked |

## Kết quả

| | Tổng | Pass | Fail | Blocked | Cần xác nhận | Not run |
|---|---|---|---|---|---|---|
| 219 TC | 219 | 189 | 15 | 10 | 2 | 3 |

- Theo ưu tiên (trên số TC đã chạy): P1 94,2 % (113/120), P2 85,3 % (58/68), P3 100 % (18/18).
- Tiêu chí kết thúc: **chưa đạt**, vì còn 2 bug High (BUG-008, BUG-010), P1 dưới 95 % và TC-E2E-001 Fail.
- 7 test bổ sung cho các TC Blocked (đặt mốc lệch 1 phút hoặc dời mốc trong DB) đều Pass.
- Thời gian chạy toàn bộ khoảng 5 phút (phần lớn là tạo và seed DB test lần đầu).

## Cách làm

- xUnit + `WebApplicationFactory<Program>`: app chạy đủ pipeline (Identity, antiforgery thật, phân quyền area). Mỗi TC là một test có mã TC trong tên và trait `Module` / `Priority`.
- SQL Server LocalDB, DB riêng `AppliedInformaticsTraining_Test`, xoá và tạo lại bằng migration mỗi lần chạy; có chốt chặn để test dừng nếu không nối vào DB test. Không dùng EF InMemory.
- Dữ liệu test theo mục 3 của TEST_CASES.md (admin01, gv01–03, hv01–05, MH01/MH02, L01–L03, câu hỏi, E01, bài thực hành).
- AI thay bằng provider giả, không gọi API thật.
- Chạy theo thứ tự P1 → P2 → P3 → M20, xuất file TRX; `tools/New-TestReport.ps1` sinh bảng tổng hợp và bảng chi tiết của TEST_REPORT.md từ TRX.
- Chưa có Playwright (cần tải trình duyệt), nên E2E chạy ở mức HTTP; TC-DEL-002 (nút Hủy của hộp xác nhận) ghi Not run.
- Sự cố: lần chạy thử đầu, cấu hình test được đặt muộn nên app đã tạo DB dev `AppliedInformaticsTraining` (máy mới clone, chưa có DB này). Đã xoá ngay và chuyển cấu hình test sang biến môi trường; không có dữ liệu dev nào bị ảnh hưởng.

## File mới

- `AppliedInformaticsTraining.Tests/` (project, `xunit.runner.json`)
  - `Infrastructure/`: `TestAppFactory.cs`, `AppFixture.cs` (seed mục 3), `AppClient.cs` (client có cookie và antiforgery), `TestBase.cs`, `TestData.cs`, `TestFiles.cs`, `ExamHelpers.cs`, `FakeAiProvider.cs`
  - `Integration/`: `SmokeTests.cs`, `M01_AuthTests.cs`, `M02_RoleTests.cs`, `M03_M05_AdminTests.cs`, `M06_M07_QuestionPracticeTests.cs`, `M08_M09_ExamConfigApprovalTests.cs`, `M10_ExamTakingTests.cs`, `M11_M14_PracticalClassTests.cs`, `M15_M16_ProgressAiTests.cs`, `M17_M20_UiSecurityE2ETests.cs`
  - `tools/New-TestReport.ps1`, `tools/bug-map.psd1`
- `docs/TEST_CASES.md`, `docs/TEST_REPORT.md`, `docs/BUGS.md`

## File sửa

- `AppliedInformaticsTraining.sln`: thêm project test.

## Chạy lại

```
cd AppliedInformaticsTraining.Tests
dotnet test --logger "trx;LogFileName=all.trx" --results-directory TestResults
pwsh tools/New-TestReport.ps1
```

Cần SQL Server LocalDB. Bộ test tự tạo và xoá DB `AppliedInformaticsTraining_Test`, không đụng DB dev.

## Việc còn lại

- Nhóm quyết định 2 mục "Cần xác nhận" (TC-EXCFG-005 số câu của đề, TC-PB-016 lịch sử bản nộp) và có cho phép nộp PDF không (BUG-009).
- Sửa bug theo thứ tự: BUG-008, BUG-010 (High), rồi BUG-005 (làm E2E-001 chạy hết luồng), sau đó các bug Medium. Sau mỗi lần sửa chạy lại bộ test.
- Thêm `TimeProvider` (BUG-014) để gỡ 6 TC đang Blocked vì thời gian.
- Nếu được phép cài Playwright: chuyển E2E-001/002 và DEL-002 sang trình duyệt thật.
