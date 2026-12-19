# BỘ TEST CASE — APPLIED INFORMATICS PRACTICAL SKILLS TRAINING SYSTEM WITH QUIZZES

| Mục | Nội dung |
|---|---|
| Phiên bản | 2.0 |
| Ngày lập | 19/12/2026 |
| Căn cứ | [KH] Kế hoạch ban đầu "Applied Informatics Training System – Project Implementation Plan"; [YC] Yêu cầu bổ sung (duyệt đề, lớp học, khóa lớp, xóa/đề xuất xóa, bài giải, nút điều hướng, AI/chi phí) |
| Công nghệ | ASP.NET Core 10 MVC, EF Core 10, SQL Server, ASP.NET Core Identity, Bootstrap 5 |
| Bố cục | Tham khảo cấu trúc tài liệu kiểm thử ISO/IEC/IEEE 29119-3, rút gọn cho đồ án |
| Đặt file | `docs/TEST_CASES.md` trong repo |

Khi [KH] và [YC] mâu thuẫn, bộ test đi theo [YC] vì là yêu cầu mới hơn. Danh sách chỗ lệch nằm ở mục 10.

---

## 0. HƯỚNG DẪN BẮT BUỘC CHO AI THỰC THI TEST

1. **Môi trường riêng.** Dùng database SQL Server riêng cho test (LocalDB, tên `AppliedInformaticsTraining_Test`), tạo bằng migration của project. Không đụng database dev hay production.
2. **Không dùng EF Core InMemory** cho các test về unique index, khóa ngoại, transaction hay chạy đồng thời. Provider InMemory không kiểm tra các ràng buộc này nên test sẽ pass giả.
3. **Công cụ:**
   - Unit và integration: xUnit trong project `AppliedInformaticsTraining.Tests` (thư mục `Unit/`, `Integration/`). Integration dùng `WebApplicationFactory<Program>` (gói `Microsoft.AspNetCore.Mvc.Testing`).
   - E2E giao diện: Playwright for .NET (`Microsoft.Playwright`).
   - Test cần đổi thời gian (hết giờ thi, khóa lớp, mở bài giải): dùng `TimeProvider` và `FakeTimeProvider`. Nếu code gọi thẳng `DateTime.Now`/`UtcNow` thì đánh TC đó **Blocked – không giả lập được thời gian**, đồng thời ghi bug mức Medium. Không tự sửa code.
   - AI: thay `IAssistantService` (hoặc `HttpMessageHandler` của nó) bằng mock trong `ConfigureTestServices`. Không gọi provider thật.
   - Request POST trong integration test phải lấy antiforgery token như trình duyệt thật. Không tắt antiforgery để test cho dễ.
4. **Map trước khi chạy.** Map từng TC sang Controller/Action/View thật. Ghi bảng map vào đầu `docs/TEST_REPORT.md` và gửi tôi xem trước.
5. **Chức năng chưa có thì không tự viết.** Đánh **Blocked – chưa triển khai**. TC nhóm M19 (tính năng tùy chọn) chưa có thì cũng đánh như vậy, không tính là Fail.
6. **Đặt tên test** chứa TC ID, ví dụ `TC_APV_007_AssignedReviewerCanApprove`.
7. **Cấm tuyệt đối:**
   - Sửa cột "Kết quả mong đợi" cho khớp với code.
   - Xóa, skip hoặc nới lỏng assertion của test đang fail.
   - Sửa code ứng dụng trong lúc chạy test. Gặp lỗi thì ghi bug, chỉ sửa khi tôi yêu cầu.
   - Đánh Pass cho TC chưa thực sự chạy.
8. **Mỗi TC Fail** phải có một bug trong `docs/BUGS.md` theo mẫu mục 8, kèm bước tái hiện và bằng chứng (log, response, screenshot).
9. **TC có nhãn [Giả định]:** chạy theo giả định. Nếu code đang làm khác thì đánh **Cần xác nhận** thay vì Fail và ghi rõ code đang làm gì.
10. **Thứ tự chạy:** P1 (smoke) → P2 → P3 → M20 (E2E). Nếu hơn 30% TC P1 fail thì dừng, báo cáo, không chạy tiếp.
11. **TC loại Manual:** ghi **Not run – Manual**, không đánh Pass.
12. **Đầu ra:** `docs/TEST_REPORT.md` theo mẫu mục 7, `docs/BUGS.md`, code test trong `AppliedInformaticsTraining.Tests`.

---

## 1. PHẠM VI

**Trong phạm vi:** toàn bộ yêu cầu cơ bản của [KH] mục 3; các yêu cầu bổ sung [YC]; bảo mật và toàn vẹn bài thi theo [KH] mục 9; ràng buộc dữ liệu theo [KH] mục 6–7; tính năng nâng cao (nhóm M19, chỉ chạy nếu đã làm).

**Ngoài phạm vi:** test tải lớn (load/stress), kiểm thử thâm nhập chuyên sâu, chất lượng nội dung do AI sinh ra, trình duyệt cũ.

---

## 2. QUY ƯỚC

**Mã TC:** `TC-<MODULE>-<số>`. Cột Nguồn: [KH] kế hoạch ban đầu, [YC] yêu cầu bổ sung.

**Mức ưu tiên:**
| Mức | Ý nghĩa |
|---|---|
| P1 | Nghiệp vụ cốt lõi hoặc bảo mật. Fail là không nghiệm thu được. |
| P2 | Quan trọng, có cách làm tạm thời. |
| P3 | Giao diện, tiện ích, tính năng tùy chọn. |

**Loại test:** Functional, Negative, Boundary, Security, UI, Concurrency, Data integrity, Manual.

**Mức nghiêm trọng của bug:**
| Mức | Ví dụ |
|---|---|
| Critical | Mất dữ liệu, vượt quyền, lộ đáp án, gian lận được thời gian thi, crash |
| High | Chức năng chính sai, không có cách làm tạm thời |
| Medium | Chức năng phụ sai hoặc có cách làm tạm thời |
| Low | Hiển thị, chính tả |

**Trạng thái:** Pass / Fail / Blocked – chưa triển khai / Blocked – không giả lập được thời gian / Cần xác nhận / Not run – Manual.

**Đối chiếu thuật ngữ:**
| Tiếng Việt | Trong code |
|---|---|
| Môn học | Module |
| Chủ đề | Topic |
| Lớp học, thành viên lớp | Class, ClassMember |
| GV / HV | Instructor / Learner |
| Câu hỏi, phương án | Question, AnswerOption |
| Đề thi, ma trận đề | Exam, ExamTopicRule |
| Lượt làm bài | ExamAttempt, AttemptQuestion, AttemptAnswer |
| Bài thực hành, tiêu chí chấm, bài nộp | PracticalExercise, ChecklistItem, PracticalSubmission |
| Tiến độ theo chủ đề | LearnerTopicProgress |
| Nhật ký AI | AIUsageLog |

---

## 3. DỮ LIỆU TEST VÀ TÀI KHOẢN

Mật khẩu lấy từ seed hoặc User Secrets. Không ghi mật khẩu vào báo cáo.

| Tài khoản | Vai trò Identity | Ghi chú |
|---|---|---|
| admin01 | Admin | Admin duy nhất lúc khởi tạo |
| gv01 | Instructor | Phụ trách lớp L01 |
| gv02 | Instructor | Không phụ trách L01. Dùng làm người duyệt được chỉ định |
| gv03 | Instructor | Phụ trách lớp L02. Không được chỉ định duyệt đề nào |
| hv01, hv02 | Learner | Thuộc L01 |
| hv03 | Learner | Thuộc L02 |
| hv04 | Learner | Chưa thuộc lớp nào |
| hv05 | Learner | Thuộc L03 (lớp đã kết thúc) |

| Dữ liệu | Mô tả |
|---|---|
| Module MH01 "Tin học văn phòng" | Topic CD01 Word, CD02 PowerPoint, CD03 Excel |
| Module MH02 | Chưa có topic, lớp hay câu hỏi |
| L01 | MH01, gv01, đang diễn ra |
| L02 | MH01, gv03, đang diễn ra |
| L03 | MH01, đã kết thúc |
| Câu hỏi | Mỗi topic ít nhất 15 câu đã publish, đủ 3 mức Easy/Medium/Hard, có cả câu một đáp án và nhiều đáp án, ít nhất 5 câu có hình, 3 câu chưa publish |
| Bài thực hành | 50 Word, 50 PowerPoint, 50 Excel; mỗi bài có file mẫu và checklist |
| Đề thi E01 | 10 câu, 15 phút, ma trận theo CD01–CD03, đã phát hành cho L01 |
| File mẫu | `ok.docx`, `ok.pptx`, `ok.xlsx`, `ok.png`; `fake.docx` và `fake.png` (file .exe đổi đuôi); `empty.docx` (0 byte); file đúng 20 MB và file lớn hơn 20 MB |

**Tham số cấu hình** (lấy giá trị thật trong `appsettings`; nếu chưa có thì dùng giá trị trong ngoặc, đánh dấu [Giả định]):
`MaxUploadMB` (20, theo [KH]), `MaxImageMB` (2), số lần đăng nhập sai trước khi khóa tài khoản (5, mặc định Identity), giới hạn gọi AI (10 lần/HV/phút), độ dài tối đa input AI (1000 ký tự), múi giờ `Asia/Ho_Chi_Minh`.

---

## 4. TIÊU CHÍ BẮT ĐẦU VÀ KẾT THÚC (đề xuất)

**Bắt đầu:** solution build được; `dotnet ef database update` chạy sạch trên DB test; seed mục 3 xong.

**Kết thúc:**
- 100% TC P1 đã chạy (không tính Blocked).
- Không còn bug Critical hoặc High đang mở.
- Tối thiểu 95% TC P1 và 85% tổng số TC đã chạy đạt Pass.
- M20-001 (E2E đầy đủ) Pass.

---

## 5. TEST CASE

### M01. Đăng ký, đăng nhập, hồ sơ — REQ-01 · Thành viên 1

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-AUTH-001 | Đăng ký hợp lệ | P1 | Functional | KH | Chưa đăng nhập | 1) Đăng ký username `nguyenvana`, email hợp lệ, mật khẩu `Abc@1234` | Tạo tài khoản thành công, vai trò mặc định Learner |
| TC-AUTH-002 | Đăng ký email trùng | P1 | Negative | KH | Đã có hv01 | 1) Đăng ký email của hv01 | Từ chối kèm thông báo rõ; không tạo tài khoản |
| TC-AUTH-003 | Đăng ký username trùng | P1 | Negative | KH | Đã có hv01 | 1) Đăng ký username `hv01` | Từ chối kèm thông báo rõ |
| TC-AUTH-004 | Độ dài username | P2 | Boundary | KH | | 1) Username 4 ký tự; 2) 5 ký tự; 3) 30 ký tự; 4) 31 ký tự | 1 và 4 bị từ chối; 2 và 3 hợp lệ |
| TC-AUTH-005 | Ký tự username | P2 | Negative | KH | | 1) `nguyen van`; 2) `nguyen-van`; 3) `nguyen.van_1` | 1 và 2 bị từ chối; 3 hợp lệ |
| TC-AUTH-006 | Email | P2 | Boundary | KH | | 1) `abc@`; 2) Email dài 254 ký tự; 3) Email dài 255 ký tự | 1 và 3 bị từ chối; 2 hợp lệ |
| TC-AUTH-007 | Quy tắc mật khẩu | P1 | Negative | KH | | 1) `Abc@123` (7 ký tự); 2) `abc@1234` (thiếu hoa); 3) `ABC@1234` (thiếu thường); 4) `Abcd@efg` (thiếu số); 5) `Abcd1234` (thiếu ký tự đặc biệt) | Cả 5 bị từ chối, thông báo nêu đúng quy tắc vi phạm |
| TC-AUTH-008 | Xác nhận mật khẩu không khớp | P2 | Negative | KH | | 1) Mật khẩu `Abc@1234`, xác nhận `Abc@1235` | Báo lỗi tại trường xác nhận |
| TC-AUTH-009 | Không tự chọn được vai trò khi đăng ký | P1 | Security | KH | | 1) Xem form đăng ký; 2) Gửi POST đăng ký có thêm trường `Role=Admin` (và `Role=Instructor`) | Form không có chọn vai trò; tài khoản tạo ra vẫn chỉ là Learner |
| TC-AUTH-010 | Đăng nhập đúng 3 vai trò | P1 | Functional | KH | | 1) Lần lượt đăng nhập admin01, gv01, hv01 | Mỗi vai trò vào đúng dashboard của mình |
| TC-AUTH-011 | Sai mật khẩu | P1 | Negative | KH | | 1) admin01 với mật khẩu sai; 2) Tài khoản không tồn tại | Cùng một thông báo chung, không tiết lộ tài khoản có tồn tại hay không |
| TC-AUTH-012 | Khóa tài khoản khi đăng nhập sai nhiều lần | P1 | Security | KH | Ngưỡng N từ cấu hình lockout | 1) Đăng nhập sai N lần; 2) Đăng nhập đúng mật khẩu ngay sau đó | Sau lần thứ N tài khoản bị khóa tạm; bước 2 vẫn không vào được |
| TC-AUTH-013 | Tài khoản bị vô hiệu không đăng nhập được | P1 | Security | KH | hv04 bị Admin vô hiệu | 1) hv04 đăng nhập đúng mật khẩu | Không vào được, có thông báo phù hợp |
| TC-AUTH-014 | Đăng xuất vô hiệu phiên | P2 | Security | KH | Đăng nhập hv01 | 1) Đăng xuất; 2) Bấm Back; 3) Gửi lại request bằng cookie cũ | Không xem lại được trang cần quyền |
| TC-AUTH-015 | Sửa hồ sơ | P2 | Functional | KH | Đăng nhập hv01 | 1) Sửa họ tên; 2) Gửi POST sửa hồ sơ với Id của hv02 | Bước 1 lưu được; bước 2 bị chặn, hồ sơ hv02 không đổi |
| TC-AUTH-016 | Quên mật khẩu | P3 | Functional | KH | Có trang Forgot Password | 1) Yêu cầu đặt lại mật khẩu cho email có và không có trong hệ thống | Cùng một thông báo, không tiết lộ email có tồn tại hay không |

### M02. Phân quyền và layout — REQ-02 · Thành viên 1

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-ROLE-001 | Chưa đăng nhập mở trang cần quyền | P1 | Security | KH | | 1) Mở URL Area Admin, Area Instructor, trang làm bài thi | Chuyển về trang đăng nhập |
| TC-ROLE-002 | Learner mở URL Admin hoặc Instructor | P1 | Security | KH | Đăng nhập hv01 | 1) Mở thẳng `/Admin/Users`, `/Instructor/Questions` | Access denied hoặc chuyển trang; không lộ dữ liệu |
| TC-ROLE-003 | Instructor mở URL Admin | P1 | Security | KH | Đăng nhập gv01 | 1) Mở `/Admin/Users`, `/Admin/Modules` | Access denied |
| TC-ROLE-004 | Learner gọi action POST quản trị | P1 | Security | KH, YC | Đăng nhập hv01 | 1) Gửi POST tới action duyệt đề, tạo module, khóa lớp, xóa HV | Đều bị từ chối (403 hoặc access denied); DB không đổi |
| TC-ROLE-005 | GV truy cập lớp không phụ trách (IDOR) | P1 | Security | KH | Đăng nhập gv01 | 1) Đổi Id trên URL sang L02 để xem danh sách HV, bài nộp, kết quả thi | 403 hoặc 404; không trả dữ liệu của L02 |
| TC-ROLE-006 | HV truy cập tài nguyên lớp khác (IDOR) | P1 | Security | KH | Đăng nhập hv03 | 1) Đổi Id để mở đề, bài thực hành, bài giải, lượt làm bài của L01 | 403 hoặc 404 |
| TC-ROLE-007 | Đúng layout theo vai trò | P3 | UI | KH | | 1) Mở trang của từng vai trò và trang login/register | Admin dùng `_AdminLayout`, Instructor `_InstructorLayout`, Learner `_LearnerLayout`, trang xác thực `_AuthLayout` |
| TC-ROLE-008 | Menu đúng theo vai trò | P2 | UI | KH, YC | | 1) So sánh menu 3 vai trò với bảng điều hướng ở [KH] mục 2 | Đúng mục theo vai trò; GV không có nút "Xóa HV", chỉ có "Đề xuất xóa" |
| TC-ROLE-009 | Trang Access Denied | P3 | UI | KH | | 1) Kích hoạt access denied | Trang thân thiện, có đường quay về dashboard |

### M03. Quản lý người dùng — REQ-03 · Thành viên 1

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-USR-001 | Danh sách người dùng | P2 | Functional | KH | Đăng nhập admin01 | 1) Tìm theo tên; 2) Lọc theo vai trò và trạng thái; 3) Chuyển trang | Kết quả đúng điều kiện; phân trang ở server |
| TC-USR-002 | Sửa thông tin cơ bản | P2 | Functional | KH | | 1) Sửa họ tên của hv01 | Lưu thành công |
| TC-USR-003 | Vô hiệu hóa và kích hoạt | P1 | Functional | KH | hv02 đang đăng nhập ở phiên khác | 1) Vô hiệu hóa hv02; 2) hv02 gửi request tiếp theo; 3) Kích hoạt lại | hv02 bị chặn ở request tiếp theo hoặc lần đăng nhập sau [Giả định]; kích hoạt lại thì đăng nhập được |
| TC-USR-004 | Gán vai trò | P1 | Functional | KH | | 1) Gán hv04 thành Instructor | hv04 vào được Area Instructor, không vào được Area Admin |
| TC-USR-005 | Không mất Admin hoạt động cuối cùng | P1 | Negative | KH | Chỉ có admin01 | 1) Vô hiệu hóa admin01; 2) Gỡ vai trò Admin của admin01; 3) Tạo admin02 rồi thử lại bước 2 | Bước 1 và 2 bị chặn kèm thông báo; bước 3 được phép |

### M04. Môn học (Module) và chủ đề (Topic) — REQ-04 · Thành viên 1

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-SUB-001 | Tạo module hợp lệ | P1 | Functional | KH | Đăng nhập admin01 | 1) Tạo module "Tin học căn bản" | Thành công, hiện trong danh sách |
| TC-SUB-002 | Trùng tên module | P2 | Negative | KH | Có MH01 | 1) Tạo module trùng tên MH01 (qua form, và insert trực tiếp DB) | Form báo lỗi; DB từ chối do unique index |
| TC-SUB-003 | Độ dài tên module, topic | P2 | Boundary | KH | | 1) Tên 1 ký tự; 2) 2 ký tự; 3) 100 ký tự; 4) 101 ký tự | 1 và 4 bị từ chối; 2 và 3 hợp lệ |
| TC-SUB-004 | Một module nhiều topic | P1 | Functional | KH, YC | Có MH02 | 1) Thêm 3 topic cho MH02 | Cả 3 hiện dưới MH02, đúng thứ tự hiển thị |
| TC-SUB-005 | Trùng tên topic | P2 | Negative | KH | | 1) Thêm topic "Word" vào MH01 (đã có); 2) Thêm topic "Word" vào MH02 | Bước 1 bị từ chối; bước 2 hợp lệ |
| TC-SUB-006 | Topic phải thuộc module | P2 | Negative | KH | | 1) Tạo topic không có ModuleId | Bị từ chối |
| TC-SUB-007 | Xóa topic đang được dùng | P1 | Data integrity | KH | CD01 có câu hỏi và bài thực hành | 1) Xóa CD01 | Bị chặn kèm thông báo; câu hỏi và bài thực hành không bị mất hay mồ côi |
| TC-SUB-008 | Xóa module đang có topic hoặc lớp | P2 | Data integrity | KH | | 1) Xóa MH01 | Bị chặn hoặc chỉ cho phép ngưng hoạt động |
| TC-SUB-009 | Module ngưng hoạt động | P2 | Functional | KH | | 1) Ngưng hoạt động MH02; 2) hv01 xem danh sách module | MH02 không hiện với Learner [Giả định] |
| TC-SUB-010 | Tìm kiếm module, topic | P3 | Functional | KH | | 1) Tìm "Excel" | Kết quả đúng |
| TC-SUB-011 | Một module nhiều lớp | P1 | Functional | YC | | 1) Xem chi tiết MH01 | Hiện đủ L01, L02, L03 |

### M05. Lớp học — REQ-05 · Thành viên 1 (đề xuất)

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-CLS-001 | Tạo lớp hợp lệ | P1 | Functional | YC | Đăng nhập admin01 | 1) Tạo lớp thuộc MH01, GV gv02, ngày bắt đầu và kết thúc hợp lệ | Thành công; TKB có 15 buổi |
| TC-CLS-002 | Tạo lớp không có GV | P1 | Negative | YC | | 1) Lưu lớp không chọn GV | Báo lỗi; không tạo |
| TC-CLS-003 | Một lớp chỉ một GV | P1 | Negative | YC | | 1) Gán thêm gv02 vào L01 (qua giao diện và POST trực tiếp) | Không cho phép; L01 vẫn chỉ có gv01 |
| TC-CLS-004 | Đổi GV phụ trách | P2 | Functional | YC | | 1) Đổi GV của L01 sang gv02; 2) gv01 mở L01; 3) gv02 mở L01 | gv01 mất quyền; gv02 có quyền |
| TC-CLS-005 | Ngày kết thúc trước ngày bắt đầu | P2 | Boundary | YC | | 1) Ngày kết thúc sớm hơn ngày bắt đầu một ngày | Báo lỗi |
| TC-CLS-006 | TKB 15 buổi | P2 | Functional | YC | | 1) Mở TKB L01 | Đúng 15 buổi, nằm trong khoảng ngày của khóa |
| TC-CLS-007 | Thêm HV vào lớp | P1 | Functional | KH, YC | | 1) Thêm hv04 vào L01 | hv04 hiện trong danh sách lớp |
| TC-CLS-008 | Thêm HV trùng | P2 | Data integrity | KH | hv01 đã ở L01 | 1) Thêm hv01 vào L01 lần nữa (qua form, và insert trực tiếp DB) | Form báo đã tồn tại; DB từ chối do unique ClassId + LearnerId |
| TC-CLS-009 | HV chỉ thấy lớp của mình | P1 | Security | YC | | 1) hv01 xem danh sách lớp | Chỉ thấy L01 |
| TC-CLS-010 | Chỉ Learner được thêm làm HV | P2 | Negative | YC | | 1) Thêm gv03 vào L01 với tư cách HV | Bị từ chối [Giả định] |

### M06. Ngân hàng câu hỏi — REQ-06 · Thành viên 2

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-QB-001 | Tạo câu một đáp án hợp lệ | P1 | Functional | KH | Đăng nhập gv01 | 1) Tạo câu CD01, độ khó Easy, 4 phương án, 1 đúng, có giải thích | Lưu thành công |
| TC-QB-002 | Câu một đáp án không có đáp án đúng | P1 | Negative | KH | | 1) Lưu với 0 đáp án đúng | Bị chặn, không publish được |
| TC-QB-003 | Câu một đáp án có 2 đáp án đúng | P1 | Negative | KH | | 1) Lưu câu loại một đáp án với 2 đáp án đúng | Bị chặn |
| TC-QB-004 | Câu nhiều đáp án hợp lệ | P1 | Functional | KH | | 1) Câu loại nhiều đáp án, 4 phương án, 2 đúng | Lưu thành công |
| TC-QB-005 | Câu nhiều đáp án chỉ có 1 đúng | P1 | Negative | KH | | 1) Câu loại nhiều đáp án với đúng 1 đáp án đúng | Bị chặn |
| TC-QB-006 | Phương án rỗng hoặc trùng | P2 | Negative | KH | | 1) Một phương án rỗng; 2) Hai phương án trùng nội dung | Cả hai bị chặn |
| TC-QB-007 | Độ dài nội dung câu | P2 | Boundary | KH | | 1) 2000 ký tự; 2) 2001 ký tự | 1 hợp lệ; 2 bị từ chối |
| TC-QB-008 | Độ khó ngoài danh sách | P2 | Negative | KH | | 1) Gửi POST với độ khó `VeryHard` | Bị từ chối ở server |
| TC-QB-009 | Câu có hình | P1 | Functional | KH, YC | | 1) Tạo câu kèm `ok.png`; 2) Xem preview; 3) Đưa vào đề, HV mở đề | Hình hiển thị đúng ở cả 3 nơi |
| TC-QB-010 | File giả dạng ảnh | P1 | Security | KH | | 1) Upload `fake.png` | Bị từ chối do kiểm tra nội dung file, không chỉ đuôi |
| TC-QB-011 | Ảnh vượt dung lượng | P2 | Boundary | KH | | 1) Ảnh đúng `MaxImageMB`; 2) Ảnh lớn hơn | 1 hợp lệ; 2 bị từ chối kèm thông báo rõ |
| TC-QB-012 | Lưu ảnh an toàn | P2 | Security | KH | Đã chạy TC-QB-009 | 1) Kiểm tra tên file trên server và giá trị trong DB | Tên file do server sinh, không dùng tên gốc; DB chỉ lưu đường dẫn tương đối |
| TC-QB-013 | Tìm, lọc, phân trang, sắp xếp | P2 | Functional | KH | Có seed | 1) Tìm theo nội dung; 2) Lọc theo module, topic, độ khó, loại câu, trạng thái publish, người tạo; 3) Đổi trang, đổi thứ tự sắp xếp | Kết quả đúng; phân trang và sắp xếp ở server |
| TC-QB-014 | GV chỉ sửa câu của mình | P1 | Security | KH | Câu Q-x do gv03 tạo | 1) gv01 mở trang sửa, gửi POST sửa và xóa Q-x | Bị chặn; Q-x không đổi |
| TC-QB-015 | Admin quản lý mọi câu | P2 | Functional | KH | | 1) admin01 xem, sửa câu do gv01 tạo | Được phép |
| TC-QB-016 | Câu chưa publish | P1 | Functional | KH | Có 3 câu chưa publish | 1) Luyện tập topic chứa các câu đó; 2) Sinh đề theo ma trận | Câu chưa publish không xuất hiện ở cả hai nơi |
| TC-QB-017 | HV không đọc được ngân hàng câu hỏi | P1 | Security | KH | Đăng nhập hv01 | 1) Mở URL ngân hàng câu hỏi; 2) Gọi `IQuestionSelectionService` qua trang dành cho HV, xem dữ liệu trả về | Bước 1 bị chặn; dữ liệu trả cho HV không chứa `IsCorrect` |

### M07. Luyện tập trắc nghiệm (Practice mode) — REQ-07 · Thành viên 3

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-PRC-001 | Tải câu theo topic | P1 | Functional | KH | Đăng nhập hv01 | 1) Chọn MH01 → CD02 | Chỉ có câu đã publish của CD02 |
| TC-PRC-002 | Không lộ đáp án trước khi nộp | P1 | Security | KH | | 1) Mở câu, xem HTML nguồn và response mạng trước khi bấm nộp | Không có đáp án đúng hay giải thích |
| TC-PRC-003 | Câu một đáp án | P1 | Functional | KH | | 1) Chọn đáp án đúng, nộp; 2) Câu khác chọn sai, nộp | Hiện đúng hoặc sai kèm giải thích |
| TC-PRC-004 | Câu nhiều đáp án | P1 | Functional | KH | Câu có đáp án đúng A, C | 1) Chọn A, C; 2) Chỉ chọn A; 3) Chọn A, B, C | 1 đúng; 2 và 3 sai; luôn hiện giải thích |
| TC-PRC-005 | Nộp khi chưa chọn | P3 | Negative | KH | | 1) Bấm nộp khi chưa chọn | Nhắc chọn đáp án, không ghi nhận lượt sai |
| TC-PRC-006 | Topic chưa có câu | P3 | UI | KH | Topic mới chưa có câu | 1) Mở luyện tập | Hiện trạng thái rỗng thân thiện, không lỗi |
| TC-PRC-007 | Kết quả luyện tập được lưu | P2 | Data integrity | KH | | 1) Làm 5 câu; 2) Kiểm tra dữ liệu dùng cho tiến độ | Có đủ 5 kết quả để tính độ chính xác theo topic |

### M08. Cấu hình và tạo đề — REQ-08 · Thành viên 3

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-EXCFG-001 | Tạo đề thi hợp lệ | P1 | Functional | KH | Đăng nhập gv01 | 1) Tiêu đề, 30 phút, 12 câu, ma trận 4 câu mỗi topic CD01–CD03, điểm đạt 5 | Lưu thành công, trạng thái Nháp |
| TC-EXCFG-002 | Thời lượng | P2 | Boundary | KH | | 1) 0 phút; 2) 1; 3) 240; 4) 241 | 1 và 4 bị từ chối; 2 và 3 hợp lệ |
| TC-EXCFG-003 | Số câu | P2 | Boundary | KH | | 1) 0 câu; 2) 1; 3) 200; 4) 201 | 1 và 4 bị từ chối; 2 và 3 hợp lệ (nếu đủ câu) |
| TC-EXCFG-004 | Ma trận vượt số câu đang có | P1 | Boundary | KH | CD02 có đúng 5 câu Hard đã publish | 1) Ma trận cần 6 câu CD02/Hard; 2) Cần đúng 5 câu | Bước 1 bị chặn kèm thông báo ô nào thiếu; bước 2 hợp lệ |
| TC-EXCFG-005 | Tổng ma trận khác số câu của đề | P2 | Negative | KH | | 1) Số câu 12, tổng ma trận 10 | Bị chặn [Giả định] |
| TC-EXCFG-006 | Chọn câu thủ công | P2 | Functional | YC | | 1) Tạo đề bằng cách chọn tay 10 câu | Đề có đúng 10 câu đã chọn |
| TC-EXCFG-007 | Đề thi chỉ lấy câu trắc nghiệm | P2 | Negative | YC | | 1) Thêm bài thực hành vào đề thi (qua giao diện và POST) | Không cho phép |
| TC-EXCFG-008 | Đề luyện tập thực hành 3 phần | P1 | Functional | YC | | 1) Tạo đề luyện tập gồm 1 bài Word, 1 PowerPoint, 1 Excel từ ngân hàng thực hành | Đủ 3 phần, đúng loại |
| TC-EXCFG-009 | Admin upload đề | P1 | Functional | YC | Đăng nhập admin01 | 1) Dùng chức năng "Upload đề" với file hợp lệ | Tạo đề, file tải lại được |
| TC-EXCFG-010 | Giao đề cho lớp mình | P1 | Security | KH | Đăng nhập gv01, đề đã duyệt | 1) Giao đề cho L01; 2) Gửi POST giao đề cho L02 | Bước 1 được; bước 2 bị chặn |
| TC-EXCFG-011 | HV chỉ thấy đề đã phát hành của lớp mình | P1 | Security | KH, YC | Có đề ở các trạng thái cho L01 | 1) hv01 xem danh sách đề; 2) hv03 xem | hv01 chỉ thấy đề Đã phát hành của L01; hv03 không thấy đề nào của L01 |

### M09. Quy trình duyệt đề — REQ-09 · Thành viên 3 (đề xuất)

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-APV-001 | Cách 1: Admin chỉ định GV upload | P1 | Functional | YC | | 1) admin01 chỉ định gv01 upload đề cho L01; 2) gv01 upload và gửi duyệt | gv01 thấy yêu cầu; sau khi gửi, đề ở Chờ duyệt |
| TC-APV-002 | Cách 2: GV tự đề xuất | P1 | Functional | YC | | 1) gv01 tạo đề, gửi duyệt | Chờ duyệt; Admin thấy trong danh sách cần duyệt |
| TC-APV-003 | Admin duyệt | P1 | Functional | YC | Đề Chờ duyệt | 1) admin01 duyệt | Đã duyệt; lịch sử ghi người duyệt và thời điểm |
| TC-APV-004 | Admin từ chối có lý do | P1 | Functional | YC | Đề Chờ duyệt | 1) Từ chối, lý do "Câu 3 sai đáp án" | Bị từ chối; gv01 thấy đúng lý do |
| TC-APV-005 | Từ chối không có lý do | P1 | Negative | YC | | 1) Lý do rỗng hoặc chỉ khoảng trắng (form và POST) | Bị chặn; trạng thái giữ Chờ duyệt |
| TC-APV-006 | Gửi lại sau khi bị từ chối | P1 | Functional | YC | Đề Bị từ chối | 1) gv01 sửa, gửi lại | Chờ duyệt; lịch sử còn lần từ chối trước |
| TC-APV-007 | Admin chỉ định GV khác duyệt | P1 | Functional | YC | Đề của gv01 Chờ duyệt | 1) admin01 chỉ định gv02; 2) gv02 duyệt | gv02 thấy đề và duyệt được; lịch sử ghi gv02 |
| TC-APV-008 | GV không được chỉ định không duyệt được | P1 | Security | YC | Như TC-APV-007 | 1) gv03 gửi POST duyệt và từ chối | Bị chặn; trạng thái không đổi |
| TC-APV-009 | Không tự duyệt đề của mình | P1 | Security | YC | Đề do gv01 upload | 1) admin01 chỉ định gv01 duyệt; 2) gv01 gửi POST duyệt | Bước 1 bị chặn kèm thông báo; bước 2 bị chặn |
| TC-APV-010 | Phát hành sai trạng thái | P1 | Negative | YC | Có đề Nháp, Chờ duyệt, Bị từ chối | 1) Phát hành từng đề | Đều bị chặn; chỉ đề Đã duyệt phát hành được |
| TC-APV-011 | Duyệt đề chưa gửi | P2 | Negative | YC | Đề Nháp | 1) admin01 duyệt | Bị chặn |
| TC-APV-012 | Hai người xử lý cùng lúc | P2 | Concurrency | YC | Đề Chờ duyệt, gv02 được chỉ định | 1) Đồng thời: admin01 từ chối, gv02 duyệt | Chỉ một thao tác thành công; trạng thái nhất quán; lịch sử chỉ ghi thao tác thành công |
| TC-APV-013 | Lịch sử duyệt đầy đủ | P1 | Data integrity | YC | Đã chạy TC-APV-001 → 007 | 1) Xem lịch sử | Có người tạo, người được chỉ định, người duyệt, thời điểm, lý do |
| TC-APV-014 | Phát hành đề đã duyệt | P1 | Functional | YC | Đề Đã duyệt cho L01 | 1) Phát hành; 2) hv01 xem; 3) hv03 xem | hv01 thấy; hv03 không thấy |
| TC-APV-015 | Sửa đề đã duyệt | P2 | Functional | YC | Đề Đã duyệt | 1) gv01 sửa nội dung | Quay về Chờ duyệt hoặc không cho sửa [Giả định] |
| TC-APV-016 | Nhãn trạng thái | P3 | UI | YC | | 1) Xem danh sách đề | Mỗi trạng thái có badge màu và nhãn riêng |

### M10. Làm bài thi có giờ, chấm tự động, lịch sử — REQ-10 · Thành viên 3

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-EXM-001 | Bắt đầu bài thi | P1 | Functional | KH | hv01, đề E01 | 1) Bấm bắt đầu | Tạo ExamAttempt; AttemptQuestion lưu đúng bộ câu và thứ tự hiển thị |
| TC-EXM-002 | Xáo trộn câu và phương án | P2 | Functional | KH | | 1) hv01 và hv02 cùng làm E01 | Thứ tự câu hoặc phương án khác nhau; cả hai vẫn đúng ma trận |
| TC-EXM-003 | Bắt đầu đồng thời | P1 | Concurrency | KH | | 1) Gửi 2 request bắt đầu E01 cùng lúc cho hv01 | Chỉ một attempt đang làm được tạo |
| TC-EXM-004 | Thời gian do server quyết định | P1 | Security | KH | Đề 15 phút | 1) Sửa đồng hồ trên trình duyệt hoặc biến JS để kéo dài giờ; 2) Nộp câu trả lời ở phút 16 theo giờ server | Bước 2 bị từ chối; hạn tính từ StartedAt + thời lượng ở server |
| TC-EXM-005 | Hết giờ tự nộp | P1 | Functional | KH | Đã trả lời 4 câu | 1) Đưa thời gian vượt hạn (FakeTimeProvider) | Server tự nộp, chấm 4 câu đã lưu, các câu còn lại tính sai |
| TC-EXM-006 | Gửi đáp án sau khi đã nộp | P1 | Negative | KH | Attempt đã nộp | 1) Gửi POST lưu đáp án | Bị từ chối; điểm không đổi |
| TC-EXM-007 | Tự lưu định kỳ | P1 | Functional | KH | | 1) Trả lời 3 câu; 2) Đóng trình duyệt; 3) Mở lại bài thi trước hạn | Còn nguyên 3 câu đã trả lời, đồng hồ tiếp tục đúng |
| TC-EXM-008 | Nộp hai lần | P1 | Concurrency | KH | | 1) Gửi 2 request nộp bài cùng lúc | Chỉ chấm một lần; điểm và trạng thái nhất quán |
| TC-EXM-009 | Chấm câu một đáp án | P1 | Functional | KH | | 1) Làm đúng 7/10 câu (đều loại một đáp án, cùng trọng số) | Điểm tương ứng 7/10 |
| TC-EXM-010 | Chấm câu nhiều đáp án | P1 | Functional | KH | Câu đúng A, C | 1) Chọn A, C; 2) Chỉ A; 3) A, B, C | Chỉ trường hợp 1 có điểm [Giả định: khớp chính xác] |
| TC-EXM-011 | Phương án không thuộc câu hỏi | P1 | Security | KH | | 1) Gửi POST đáp án với OptionId của câu khác | Bị từ chối |
| TC-EXM-012 | Đạt hoặc không đạt | P2 | Boundary | KH | Điểm đạt 5 | 1) Điểm 4.9; 2) 5.0 | 1 Không đạt; 2 Đạt [Giả định: điểm ≥ điểm đạt là Đạt] |
| TC-EXM-013 | Xem lại bài sau khi nộp | P1 | Functional | KH | Attempt đã nộp | 1) Mở trang xem lại | Từng câu, đáp án đã chọn, đúng/sai, giải thích |
| TC-EXM-014 | Không lộ đáp án trong lúc thi | P1 | Security | KH | Đang làm bài | 1) Xem HTML nguồn và response mạng | Không có cờ đáp án đúng |
| TC-EXM-015 | Lịch sử không đổi khi sửa ngân hàng | P1 | Data integrity | KH | Attempt cũ có câu Q1 | 1) Sửa nội dung và đáp án đúng của Q1; 2) Xem lại attempt cũ | Attempt cũ giữ nội dung, thứ tự và điểm cũ |
| TC-EXM-016 | Quyền xem kết quả | P1 | Security | KH | | 1) hv02 mở attempt của hv01; 2) gv01 mở attempt của hv01; 3) gv03 mở attempt của hv01 | 1 và 3 bị chặn; 2 được |
| TC-EXM-017 | Lịch sử lượt làm | P2 | Functional | KH | hv01 có nhiều attempt | 1) Mở lịch sử; 2) Lọc và chuyển trang | Có điểm, thời lượng, giờ bắt đầu và kết thúc, trạng thái; lọc và phân trang đúng |
| TC-EXM-018 | Mất kết nối rồi vào lại | P2 | Functional | KH | | 1) Ngắt mạng 30 giây trong lúc làm; 2) Kết nối lại | Tiếp tục được, không mất câu đã lưu; log có sự kiện kết nối lại |

### M11. Bài thực hành, nộp file, chấm checklist — REQ-11 · Thành viên 4

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-PB-001 | Seed đủ số lượng | P1 | Data integrity | YC | Đã seed | 1) Đếm theo loại | Word 50, PowerPoint 50, Excel 50 |
| TC-PB-002 | Tạo bài thực hành | P1 | Functional | KH | Đăng nhập gv01 | 1) Tạo bài cho từng loại với tiêu đề, topic, hướng dẫn, file mẫu, kết quả mẫu, thời gian, điểm tối đa, hạn nộp | Lưu thành công |
| TC-PB-003 | Điểm tối đa | P2 | Boundary | KH | | 1) Điểm tối đa 0 | Bị từ chối |
| TC-PB-004 | Tổng điểm checklist | P1 | Boundary | KH | Điểm tối đa 10 | 1) Checklist tổng 11; 2) Tổng đúng 10 | 1 bị từ chối; 2 hợp lệ |
| TC-PB-005 | Điểm tiêu chí âm | P2 | Negative | KH | | 1) Tiêu chí -1 điểm | Bị từ chối |
| TC-PB-006 | Lọc theo loại | P2 | Functional | YC | | 1) Lọc Excel | Chỉ có bài Excel, có phân trang |
| TC-PB-007 | Tải file mẫu | P1 | Functional | KH | Bài đã publish, giao cho L01 | 1) hv01 tải | Tải được, đúng file |
| TC-PB-008 | Tải file mẫu không có quyền | P1 | Security | KH | | 1) hv01 tải file của bài chưa publish; 2) hv03 tải file bài chỉ giao cho L01 | Cả hai bị chặn |
| TC-PB-009 | Nộp đúng định dạng | P1 | Functional | KH | | 1) Nộp `ok.docx`, `ok.pptx`, `ok.xlsx` cho bài đúng loại | Thành công, lưu thời điểm nộp, trạng thái Pending |
| TC-PB-010 | Sai định dạng | P1 | Negative | KH | | 1) Nộp `ok.xlsx` cho bài Word; 2) Nộp file `.pdf` | Bị từ chối kèm thông báo hữu ích |
| TC-PB-011 | Dung lượng | P2 | Boundary | KH | | 1) File đúng 20 MB; 2) Lớn hơn 20 MB | 1 hợp lệ; 2 bị từ chối kèm thông báo |
| TC-PB-012 | File đổi đuôi | P1 | Security | KH | | 1) Nộp `fake.docx` | Bị từ chối do kiểm tra chữ ký file |
| TC-PB-013 | File rỗng | P3 | Negative | KH | | 1) Nộp `empty.docx` | Bị từ chối |
| TC-PB-014 | Tên file nguy hiểm | P1 | Security | KH | | 1) Tên `../../hack.docx`; 2) Tên có tiếng Việt và ký tự đặc biệt | File chỉ nằm trong thư mục lưu trữ; tên trên server do server sinh; tải về vẫn mở được |
| TC-PB-015 | Nộp sau hạn | P1 | Boundary | KH | Hạn nộp là thời điểm T | 1) Nộp lúc T − 1 phút; 2) Nộp lúc T + 1 phút | 1 hợp lệ; 2 bị chặn |
| TC-PB-016 | Nộp lại | P2 | Functional | KH | hv01 đã nộp | 1) Nộp lại khi bài đang Pending; 2) Nộp lại khi đã Graded | 1: giữ bản mới nhất, còn lịch sử bản cũ; 2: bị chặn [Giả định] |
| TC-PB-017 | Không tải bài của người khác | P1 | Security | KH | hv02 đã nộp | 1) hv01 dùng link hoặc Id bài của hv02 | Bị chặn |
| TC-PB-018 | GV chấm theo checklist | P1 | Functional | KH | Bài Pending của hv01 | 1) gv01 nhập điểm từng tiêu chí và nhận xét | Tổng điểm tự tính đúng; trạng thái Graded |
| TC-PB-019 | Điểm tiêu chí vượt giới hạn | P1 | Boundary | KH | Tiêu chí tối đa 2 điểm | 1) Nhập 2.5; 2) Nhập -0.5 | Cả hai bị từ chối |
| TC-PB-020 | Trả bài yêu cầu nộp lại | P2 | Functional | KH | | 1) gv01 chọn Returned for Resubmission kèm nhận xét; 2) hv01 nộp lại | Trạng thái đổi đúng; hv01 nộp lại được |
| TC-PB-021 | Chấm bài lớp không phụ trách | P1 | Security | KH | Bài nộp của hv03 (L02) | 1) gv01 mở trang chấm, gửi POST chấm | Bị chặn |
| TC-PB-022 | HV xem điểm và nhận xét | P2 | Functional | KH | | 1) hv01 xem trước khi chấm; 2) Xem sau khi chấm | Trước: thấy Pending; sau: thấy điểm từng tiêu chí và nhận xét của mình |

### M12. Bài giải tham khảo — REQ-12 · Thành viên 4 (đề xuất)

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-SOL-001 | GV upload bài giải | P1 | Functional | YC | Đăng nhập gv01 | 1) Upload bài giải cho bài tập của L01 | Lưu thành công |
| TC-SOL-002 | Upload cho lớp không phụ trách | P1 | Security | YC | Đăng nhập gv01 | 1) Gửi POST upload bài giải cho bài của L02 | Bị chặn |
| TC-SOL-003 | HV tải bài giải đã mở | P1 | Functional | YC | Bài giải đã mở | 1) hv01 tải | Tải được, file mở được |
| TC-SOL-004 | Tải trước thời điểm mở | P1 | Security | YC | Chưa đến giờ mở | 1) hv01 bấm tải; 2) Gọi thẳng URL file | Cả hai bị chặn |
| TC-SOL-005 | HV lớp khác tải | P1 | Security | YC | Bài giải L01 đã mở | 1) hv03 dùng link trực tiếp | Bị chặn |
| TC-SOL-006 | Chưa đăng nhập mở link | P1 | Security | YC, KH | | 1) Mở link ở cửa sổ ẩn danh; 2) Đoán đường dẫn trong `wwwroot/uploads` | Bị chặn; file không truy cập được qua đường dẫn tĩnh |
| TC-SOL-007 | Mở sau hạn nộp | P2 | Boundary | YC | Cấu hình "mở sau hạn nộp" | 1) Tải lúc hạn − 1 phút; 2) Hạn + 1 phút | 1 bị chặn; 2 tải được |

### M13. Khóa lớp học — REQ-13 · Thành viên 1 (đề xuất)

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-LOCK-001 | Lớp hết hạn tự khóa | P1 | Functional | YC | L03 đã qua ngày kết thúc | 1) Xem trạng thái L03 | Đã khóa |
| TC-LOCK-002 | Biên thời gian khóa | P1 | Boundary | YC | Lớp kết thúc ngày D | 1) 23:59 ngày D; 2) 00:00 ngày D+1 (giờ Việt Nam) | 1 còn mở; 2 đã khóa [Giả định] |
| TC-LOCK-003 | HV ở lớp bị khóa | P1 | Functional | YC | hv05 thuộc L03 | 1) Xem điểm và bài cũ; 2) Nộp bài mới qua giao diện; 3) Gửi POST nộp bài; 4) Bắt đầu bài thi | 1 được; 2, 3, 4 bị chặn |
| TC-LOCK-004 | Admin khóa thủ công | P1 | Functional | YC | L01 đang diễn ra | 1) admin01 khóa L01; 2) hv01 nộp bài | Bị chặn |
| TC-LOCK-005 | Admin mở khóa | P2 | Functional | YC | L01 đang khóa | 1) Mở khóa; 2) hv01 nộp bài | Nộp được |
| TC-LOCK-006 | Khóa không mất dữ liệu | P1 | Data integrity | YC | | 1) Đếm điểm, attempt, bài nộp của L01; 2) Khóa; 3) Đếm lại | Bằng nhau |
| TC-LOCK-007 | GV không khóa được lớp | P2 | Security | YC | Đăng nhập gv01 | 1) Gửi POST khóa L01 | Bị chặn [Giả định: chỉ Admin] |

### M14. Xóa học viên và đề xuất xóa — REQ-14 · Thành viên 1 (đề xuất)

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-DEL-001 | Admin xóa HV thêm nhầm | P1 | Functional | YC | hv04 vừa bị thêm nhầm vào L01 | 1) Bấm Xóa; 2) Nhập lý do, xác nhận | Có hộp xác nhận; hv04 không còn trong danh sách L01 |
| TC-DEL-002 | Hủy xác nhận | P2 | Functional | YC | | 1) Bấm Xóa rồi Hủy | Không xóa |
| TC-DEL-003 | Xóa mềm | P1 | Data integrity | YC | Đã chạy TC-DEL-001 | 1) Kiểm tra DB | Bản ghi còn, có cờ hoặc thời điểm xóa; giao diện không hiện |
| TC-DEL-004 | Ghi log xóa | P1 | Data integrity | YC | | 1) Xem log | Có người xóa, thời điểm, lý do |
| TC-DEL-005 | Xóa không có lý do | P2 | Negative | YC | | 1) Xác nhận với lý do rỗng | Bị chặn [Giả định] |
| TC-DEL-006 | GV không xóa trực tiếp | P1 | Security | YC | Đăng nhập gv01 | 1) Kiểm tra giao diện; 2) Gửi POST xóa HV | Không có nút Xóa; POST bị chặn; dữ liệu không đổi |
| TC-DEL-007 | GV gửi đề xuất xóa | P1 | Functional | YC | | 1) gv01 đề xuất xóa hv02 khỏi L01, lý do "Thêm nhầm lớp" | Đề xuất chờ duyệt; Admin thấy |
| TC-DEL-008 | Đề xuất không có lý do | P2 | Negative | YC | | 1) Lý do rỗng | Bị chặn |
| TC-DEL-009 | Admin duyệt đề xuất | P1 | Functional | YC | Có đề xuất | 1) admin01 duyệt | hv02 bị xóa mềm; gv01 thấy kết quả |
| TC-DEL-010 | Admin từ chối đề xuất | P1 | Functional | YC | | 1) admin01 từ chối | HV vẫn ở lớp; gv01 thấy kết quả |
| TC-DEL-011 | Đề xuất ở lớp không phụ trách | P1 | Security | YC | | 1) gv01 gửi POST đề xuất xóa hv03 khỏi L02 | Bị chặn |
| TC-DEL-012 | Đề xuất trùng | P3 | Negative | YC | Đã có đề xuất chờ cho hv01 | 1) Gửi thêm đề xuất cho hv01 | Bị chặn hoặc gộp |
| TC-DEL-013 | HV đã bị xóa mất quyền vào lớp | P1 | Security | YC | hv02 bị xóa khỏi L01 | 1) hv02 đăng nhập lại, mở L01 và tài nguyên L01 | Không truy cập được |

### M15. Tiến độ và thống kê — REQ-15 · Thành viên 5

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-PROG-001 | Dashboard HV | P2 | Functional | KH | hv01 có dữ liệu | 1) Mở dashboard | Có topic hoàn thành, attempt gần đây, độ chính xác theo topic, trạng thái bài thực hành |
| TC-PROG-002 | Tính độ chính xác theo topic | P1 | Functional | KH | hv01 làm 10 câu CD01, đúng 7 | 1) Xem tiến độ CD01 | 70% |
| TC-PROG-003 | Ngưỡng hoàn thành topic | P2 | Boundary | KH | Ngưỡng cấu hình X% | 1) Độ chính xác X − 1%; 2) Đúng X% | 1 chưa hoàn thành; 2 hoàn thành [Giả định: ≥ ngưỡng] |
| TC-PROG-004 | HV chỉ thấy dữ liệu của mình | P1 | Security | KH | | 1) hv01 đổi Id để xem tiến độ hv02 | Bị chặn |
| TC-PROG-005 | Thống kê lớp của GV | P2 | Functional | KH | | 1) gv01 xem thống kê L01; 2) Lọc theo module, topic, khoảng ngày | Có tỷ lệ đạt, điểm TB, mức nắm vững topic, thời gian TB mỗi câu; lọc đúng |
| TC-PROG-006 | GV không xem thống kê lớp khác | P1 | Security | KH | | 1) gv01 lọc theo L02 hoặc đổi Id | Bị chặn |
| TC-PROG-007 | Không trùng dòng tiến độ | P2 | Data integrity | KH | | 1) hv01 làm CD01 nhiều lần; 2) Kiểm tra DB | Chỉ một dòng LearnerTopicProgress cho hv01 + CD01 |
| TC-PROG-008 | HV chưa có dữ liệu | P2 | Negative | KH | hv04 mới | 1) Mở dashboard và tiến độ | Trạng thái rỗng thân thiện, không lỗi chia cho 0 |

### M16. AI hỗ trợ — REQ-16 · Thành viên 5

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-AI-001 | Không lộ API key | P1 | Security | KH, YC | | 1) Quét source, lịch sử git, `appsettings*.json` đã commit; 2) Xem HTML nguồn và response mạng của trang có AI | Không có key; key đọc từ User Secrets hoặc biến môi trường, không bao giờ gửi xuống trình duyệt |
| TC-AI-002 | Gợi ý khi luyện tập | P1 | Functional | KH | Mock trả kết quả hợp lệ | 1) hv01 bấm gợi ý ở Practice | Hiện gợi ý, không hiện thẳng đáp án đúng [Giả định] |
| TC-AI-003 | Giải thích câu sai | P2 | Functional | KH | Mock | 1) hv01 trả lời sai, bấm giải thích | Hiện giải thích |
| TC-AI-004 | Provider lỗi hoặc quá giờ chờ | P1 | Negative | KH, YC | Mock trả 500, sau đó mock treo quá timeout | 1) Bấm gợi ý | Thông báo thân thiện; trang không crash; AIUsageLog ghi trạng thái lỗi |
| TC-AI-005 | Hết quota | P2 | Negative | KH, YC | Mock trả 429 | 1) Bấm gợi ý | Có thông báo; không tự gọi lại liên tục; log ghi trạng thái |
| TC-AI-006 | Giới hạn số lần gọi | P2 | Boundary | KH | Giới hạn N lần/phút | 1) Gọi N lần; 2) Gọi lần N+1 | 1 được; 2 bị chặn kèm thông báo, không gọi tới provider |
| TC-AI-007 | Giới hạn độ dài input | P2 | Boundary | KH | | 1) Input dài đúng giới hạn; 2) Vượt 1 ký tự | 1 được; 2 bị từ chối trước khi gọi provider |
| TC-AI-008 | Ghi AIUsageLog | P2 | Data integrity | KH | | 1) Gọi 3 lần (1 thành công, 1 lỗi, 1 bị giới hạn) | Có 3 dòng log với UserId, Feature, Tokens, CreatedAt, Status; không có API key trong log |
| TC-AI-009 | Không có AI trong lúc thi | P1 | Security | KH, YC | hv01 đang làm bài thi | 1) Tìm nút gợi ý; 2) Gửi request gợi ý kèm Id câu của attempt đang làm | Không có nút; request bị từ chối |
| TC-AI-010 | AI yêu cầu đăng nhập | P1 | Security | KH | Chưa đăng nhập | 1) Gọi endpoint AI | Bị chặn |
| TC-AI-011 | Nháp câu hỏi do AI soạn | P1 | Functional | KH | Đăng nhập gv01, mock | 1) Yêu cầu AI soạn 3 câu cho CD01; 2) Luyện tập CD01 và sinh đề; 3) gv01 sửa, duyệt 1 câu | Câu mới ở trạng thái Draft/PendingReview; không xuất hiện ở bước 2; chỉ câu đã duyệt mới publish được |
| TC-AI-012 | Đổi provider bằng cấu hình | P3 | Functional | YC | | 1) Đổi provider trong cấu hình, khởi động lại | Chạy được, không phải sửa code |
| TC-AI-013 | Báo cáo chi phí AI | P3 | Manual | YC | | 1) Mở `docs/AI_API_REPORT.md` | Có provider, cách tính phí, ước tính chi phí, link nguồn giá và ngày tra cứu |

### M17. Giao diện — REQ-17 · Thành viên 5 (tích hợp)

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-UI-001 | Nút điều hướng có icon | P2 | UI | YC | | 1) Mở mọi trang có Quay lại/Tiếp theo (lấy danh sách từ code) | Nút có icon mũi tên kèm chữ hoặc tooltip |
| TC-UI-002 | Nút ở câu đầu và câu cuối | P2 | Boundary | YC | Đang làm bài | 1) Câu đầu; 2) Câu cuối | Câu đầu: Quay lại bị vô hiệu; câu cuối: Tiếp theo đổi thành Nộp bài hoặc bị vô hiệu |
| TC-UI-003 | Đồng nhất nút | P3 | UI | YC | | 1) So sánh vị trí, kiểu nút giữa các trang | Giống nhau |
| TC-UI-004 | Cảnh báo khi rời bài thi | P1 | Functional | KH, YC | Đang làm bài | 1) Bấm Quay lại hoặc đóng tab; 2) Chọn ở lại | Có cảnh báo; ở lại thì câu trả lời giữ nguyên |
| TC-UI-005 | Màn hình thi | P1 | UI | KH | | 1) Mở bài thi | Có thời gian còn lại, số thứ tự câu, trạng thái đã trả lời, hộp xác nhận khi nộp |
| TC-UI-006 | Dùng bàn phím | P3 | UI | KH | | 1) Dùng Tab và Enter thao tác form và nút điều hướng | Thao tác được; có label hoặc `aria-label` |
| TC-UI-007 | Desktop và mobile | P2 | UI | KH | | 1) Mở các trang chính ở 1280px và 390px | Sidebar thu gọn; bảng cuộn ngang hoặc thành thẻ; nút thi dễ bấm; không vỡ layout |
| TC-UI-008 | Thông báo validation | P3 | UI | KH | | 1) Gửi form sai ở các trang chính | Lỗi hiện ngay tại trường, rõ ràng |
| TC-UI-009 | Bảng màu | P3 | Manual | KH | | 1) So với bảng màu ở [KH] mục 8 | Đúng định hướng navy/xanh dương/trắng |
| TC-UI-010 | Trạng thái rỗng | P3 | UI | KH | | 1) Mở các danh sách khi chưa có dữ liệu | Có thông báo rỗng thân thiện |

### M18. Bảo mật chung và toàn vẹn bài thi — NFR-01 · Tất cả thành viên

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-SEC-001 | Chống XSS | P1 | Security | KH | | 1) Nhập `<script>alert(1)</script>` vào nội dung câu hỏi, giải thích, tên module, nhận xét chấm, lý do từ chối, lý do đề xuất xóa; 2) Mở các trang hiển thị | Hiển thị dạng chữ, script không chạy |
| TC-SEC-002 | Chống SQL injection | P1 | Security | KH | | 1) Nhập `' OR 1=1 --` vào ô tìm kiếm và bộ lọc | Không lộ dữ liệu, không lỗi 500 |
| TC-SEC-003 | Antiforgery | P1 | Security | KH | | 1) Gửi POST thay đổi dữ liệu không kèm token | Bị từ chối (400) |
| TC-SEC-004 | HTTPS và cookie | P2 | Security | KH | Cấu hình production | 1) Mở bằng HTTP; 2) Xem thuộc tính cookie đăng nhập | Chuyển sang HTTPS; cookie có `Secure` và `HttpOnly` |
| TC-SEC-005 | Không lộ stack trace | P2 | Security | KH | Cấu hình production | 1) Gây lỗi (Id sai kiểu) | Trang lỗi chung, không có stack trace hay câu SQL |
| TC-SEC-006 | Mật khẩu được hash | P1 | Security | KH | | 1) Xem bảng AspNetUsers | Chỉ có PasswordHash, không có mật khẩu dạng chữ |
| TC-SEC-007 | Không commit bí mật | P1 | Security | KH | | 1) Quét repo tìm connection string thật, mật khẩu, API key | Không có; dùng User Secrets hoặc biến môi trường |
| TC-SEC-008 | Ghi log toàn vẹn bài thi | P2 | Data integrity | KH | | 1) Bắt đầu thi, chuyển tab 2 lần, mất kết nối rồi vào lại, nộp bài | Log có đủ sự kiện kèm thời gian |
| TC-SEC-009 | Ghi lịch sử sửa điểm | P2 | Data integrity | KH | Bài đã chấm | 1) gv01 sửa điểm | Có lịch sử: điểm cũ, điểm mới, người sửa, thời điểm |
| TC-SEC-010 | Log không sửa được | P2 | Security | KH, YC | | 1) Tìm chức năng sửa hoặc xóa log; 2) Gửi request thử (nếu có endpoint) | Không có; request bị chặn |
| TC-SEC-011 | Danh sách lớn tải nhanh | P3 | Functional | KH | 150 bài thực hành, 300 câu hỏi | 1) Mở danh sách | Có phân trang; tải dưới 2 giây trên máy dev [Giả định ngưỡng] |

### M19. Tính năng nâng cao (tùy chọn) — REQ-19 · Thành viên 5, 4

Chưa làm thì đánh **Blocked – chưa triển khai**, không tính là Fail.

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-OPT-001 | Luyện tập thích ứng | P3 | Functional | KH | hv01 yếu nhất ở CD03 | 1) Mở trang luyện tập được đề xuất | Ưu tiên câu CD03; câu từng làm sai được xếp lịch ôn lại |
| TC-OPT-002 | Điểm thưởng, huy hiệu, bảng xếp hạng | P3 | Functional | KH | | 1) Hoàn thành hoạt động; 2) Xem bảng xếp hạng | Điểm, huy hiệu, chuỗi ngày đúng quy tắc; bảng xếp hạng không lộ email hay thông tin cá nhân |
| TC-OPT-003 | Xuất PDF/Excel | P3 | Functional | KH | | 1) Xuất phiếu điểm, báo cáo lớp; 2) hv01 thử xuất báo cáo lớp | Số liệu khớp DB; bước 2 bị chặn |
| TC-OPT-004 | Import ngân hàng câu hỏi | P3 | Data integrity | KH | File có 1 dòng lỗi | 1) Import | Báo rõ dòng lỗi; không import một nửa [Giả định: chạy trong transaction] |
| TC-OPT-005 | Tự kiểm tra file Office | P3 | Functional | KH | | 1) Nộp file đạt và không đạt một quy tắc kiểm tra được | Kết quả từng tiêu chí; tách rõ phần máy kiểm tra và phần GV đánh giá |
| TC-OPT-006 | Chứng chỉ | P3 | Functional | KH | hv01 đạt điều kiện | 1) Xem và tải chứng chỉ | Chỉ hv01 xem được chứng chỉ của mình |

### M20. Kịch bản đầu cuối (E2E) — REQ-20 · Thành viên 5

| ID | Tiêu đề | Ưu tiên | Loại | Nguồn | Tiền điều kiện | Bước thực hiện & dữ liệu | Kết quả mong đợi |
|---|---|---|---|---|---|---|---|
| TC-E2E-001 | Luồng đầy đủ | P1 | Functional | KH, YC | DB test sạch, chỉ có tài khoản | 1) Admin tạo module, topic, lớp, thêm HV; 2) GV tạo câu hỏi và bài thực hành; 3) GV gửi đề, Admin duyệt, GV phát hành cho lớp; 4) HV luyện tập; 5) HV thi và xem kết quả; 6) HV nộp bài thực hành; 7) GV chấm; 8) HV xem điểm, nhận xét và tiến độ | Mọi bước chạy được nối tiếp nhau; dữ liệu bước sau khớp bước trước |
| TC-E2E-002 | Luồng cuối khóa | P2 | Functional | YC | Lớp có dữ liệu học tập | 1) Đưa thời gian qua ngày kết thúc; 2) HV xem điểm; 3) HV thử nộp bài; 4) HV tải bài giải đã mở | 2 và 4 được; 3 bị chặn |

---

## 6. MA TRẬN TRUY VẾT (RTM)

### 6.1. Yêu cầu → test case

| Mã | Yêu cầu | Nguồn | Test case |
|---|---|---|---|
| REQ-01 | Đăng ký, đăng nhập, hồ sơ, quy tắc Identity | KH 3.1, 7 | TC-AUTH-001 → 016 |
| REQ-02 | Phân quyền, layout | KH 2, 9; YC | TC-ROLE-001 → 009 |
| REQ-03 | Quản lý người dùng | KH 4 (TV1) | TC-USR-001 → 005 |
| REQ-04 | Module 1–n Topic, ràng buộc tên, xóa an toàn | KH 3.2, 6; YC | TC-SUB-001 → 011 |
| REQ-05 | Lớp học: 1 GV, nhiều HV, TKB 15 buổi, ngày bắt đầu/kết thúc | YC; KH 6 | TC-CLS-001 → 010 |
| REQ-06 | Ngân hàng câu hỏi một/nhiều đáp án, có hình | KH 3.3; YC | TC-QB-001 → 017 |
| REQ-07 | Luyện tập trắc nghiệm, phản hồi ngay | KH 3.5 | TC-PRC-001 → 007 |
| REQ-08 | Cấu hình đề, ma trận, đề luyện tập thực hành, upload đề, giao đề | KH 3.6; YC | TC-EXCFG-001 → 011 |
| REQ-09 | Duyệt đề: 2 cách tạo, chỉ định GV khác duyệt, lịch sử | YC | TC-APV-001 → 016 |
| REQ-10 | Thi có giờ, tự nộp, chấm tự động, lịch sử, ảnh chụp câu hỏi | KH 3.6–3.7, 9 | TC-EXM-001 → 018 |
| REQ-11 | Bài thực hành, nộp file, chấm checklist | KH 3.4, 3.8; YC | TC-PB-001 → 022 |
| REQ-12 | Bài giải tham khảo | YC | TC-SOL-001 → 007 |
| REQ-13 | Khóa lớp | YC | TC-LOCK-001 → 007 |
| REQ-14 | Chỉ Admin xóa HV; GV đề xuất xóa | YC | TC-DEL-001 → 013, TC-ROLE-008 |
| REQ-15 | Tiến độ, thống kê | KH 3.9, TV5 | TC-PROG-001 → 008 |
| REQ-16 | AI: gợi ý, giới hạn, log, nháp câu hỏi, chi phí | KH TV5, 9; YC | TC-AI-001 → 013 |
| REQ-17 | Giao diện, nút điều hướng, responsive | KH 8; YC | TC-UI-001 → 010 |
| NFR-01 | Bảo mật, toàn vẹn bài thi | KH 7, 9 | TC-SEC-001 → 011 |
| REQ-19 | Tính năng nâng cao | KH 3 (Advanced) | TC-OPT-001 → 006 |
| REQ-20 | Kịch bản tích hợp | KH 4 (checklist tích hợp) | TC-E2E-001 → 002 |

### 6.2. 13 test case thiết yếu trong kế hoạch ban đầu → bộ này

| [KH] | Nội dung | Test case tương ứng |
|---|---|---|
| TC-01 | Đăng ký hợp lệ | TC-AUTH-001 |
| TC-02 | Email/username trùng | TC-AUTH-002, 003 |
| TC-03 | Learner mở URL Admin | TC-ROLE-002 |
| TC-04 | Câu không có đáp án đúng | TC-QB-002 |
| TC-05 | Luyện tập câu nhiều đáp án | TC-PRC-004 |
| TC-06 | Hết giờ thi | TC-EXM-005 |
| TC-07 | Bắt đầu thi đồng thời | TC-EXM-003 |
| TC-08 | Xem đáp án trước khi nộp | TC-EXM-014, TC-PRC-002, TC-QB-017 |
| TC-09 | File sai định dạng hoặc quá lớn | TC-PB-010, 011 |
| TC-10 | GV chấm bài lớp không phụ trách | TC-PB-021 |
| TC-11 | Xem lại bài sau khi sửa ngân hàng | TC-EXM-015 |
| TC-12 | AI lỗi hoặc vượt giới hạn | TC-AI-004, 005 |
| TC-13 | Desktop và mobile | TC-UI-007 |

**Tổng: 219 test case.**

---

## 7. MẪU BÁO CÁO KẾT QUẢ (`docs/TEST_REPORT.md`)

```
# BÁO CÁO KIỂM THỬ
Ngày chạy: ... | Commit: ... | Môi trường: ... | Người/AI chạy: ...

## Bảng map TC → Controller/Action/View
| TC ID | Controller/Action hoặc trang | File test |

## Tổng hợp
| Module | Thành viên | Tổng | Pass | Fail | Blocked | Cần xác nhận | Not run |
| Tổng   |            |      |      |      |         |              |         |

Theo ưu tiên: P1 ...% Pass | P2 ...% | P3 ...%
Đạt tiêu chí kết thúc (mục 4)? Có / Không — lý do

## Chi tiết
| TC ID | Trạng thái | Kết quả thực tế | Bug ID | Bằng chứng |

## Bug Critical/High đang mở
## Danh sách "Cần xác nhận"
## Danh sách "Blocked" (ghi rõ lý do: chưa triển khai / không giả lập được thời gian)
```

---

## 8. MẪU BÁO BUG (`docs/BUGS.md`)

```
### BUG-001: <tiêu đề ngắn>
- TC liên quan: TC-...
- Module / Thành viên phụ trách: ...
- Mức độ: Critical / High / Medium / Low
- Môi trường: ...
- Tiền điều kiện: ...
- Bước tái hiện: 1) ... 2) ...
- Kết quả mong đợi: ...
- Kết quả thực tế: ...
- Bằng chứng: <log / response / screenshot>
- Vị trí nghi ngờ trong code: <file:dòng>
```

---

## 9. GIẢ ĐỊNH CẦN XÁC NHẬN

1. Tài khoản bị vô hiệu bị chặn ở request kế tiếp hay chỉ từ lần đăng nhập sau (TC-USR-003).
2. Module ngưng hoạt động thì Learner không thấy (TC-SUB-009).
3. Chỉ user vai trò Learner được thêm làm HV của lớp (TC-CLS-010).
4. Tổng ma trận phải bằng số câu của đề (TC-EXCFG-005).
5. Sửa đề đã duyệt thì quay về Chờ duyệt hay không cho sửa (TC-APV-015).
6. Câu nhiều đáp án chấm theo khớp chính xác, không cho điểm từng phần (TC-EXM-010). [KH] để mở chỗ này.
7. Điểm bằng điểm đạt là Đạt (TC-EXM-012).
8. Nộp lại được khi bài đang Pending hoặc Returned, bị chặn khi đã Graded (TC-PB-016).
9. Lớp tự khóa sau khi hết ngày kết thúc, theo giờ Việt Nam (TC-LOCK-002).
10. Chỉ Admin được khóa/mở khóa lớp (TC-LOCK-007).
11. "Khóa lớp học của HV" là khóa cả lớp hay khóa riêng từng HV. Nếu có khóa riêng thì phải bổ sung test case.
12. Lý do xóa HV là bắt buộc (TC-DEL-005).
13. Hoàn thành topic khi độ chính xác ≥ ngưỡng (TC-PROG-003).
14. Gợi ý AI không đưa thẳng đáp án đúng (TC-AI-002).
15. Giá trị cấu hình mặc định ở mục 3 (ảnh 2 MB, khóa sau 5 lần sai, AI 10 lần/phút, input 1000 ký tự).

---

## 10. CHỖ LỆCH GIỮA KẾ HOẠCH BAN ĐẦU [KH] VÀ YÊU CẦU BỔ SUNG [YC]

| # | Chỗ lệch | Bộ test đi theo | Việc cần làm trong code |
|---|---|---|---|
| 1 | [KH]: GV tạo đề rồi giao thẳng cho lớp. [YC]: đề phải được duyệt trước khi phát hành | [YC] | Bảng Exam trong [KH] chỉ có `IsPublished`. Cần thêm trạng thái duyệt, người được chỉ định upload, người được chỉ định duyệt, bảng lịch sử duyệt |
| 2 | Bảng Class trong [KH] chỉ có ClassId, Name, InstructorId | [YC] | Thêm ModuleId, ngày bắt đầu, ngày kết thúc, trạng thái khóa, bảng TKB (buổi học) |
| 3 | "Luyện tập": [KH] là luyện câu trắc nghiệm theo topic; [YC] là đề luyện tập Word/PPT/Excel từ ngân hàng thực hành | Giữ cả hai | M07 test luyện trắc nghiệm; TC-EXCFG-008 test đề luyện tập thực hành |
| 4 | Giới hạn upload: [KH] ví dụ 20 MB; bản 1.0 của bộ test dùng 10 MB | [KH] 20 MB | Đặt `MaxUploadMB` trong appsettings |
| 5 | "Khóa": [KH] có vô hiệu hóa tài khoản; [YC] có khóa lớp | Test cả hai | Hai chức năng riêng: `ApplicationUser.IsActive` và trạng thái khóa của Class |
| 6 | [KH] cấu hình đề có điểm đạt nhưng bảng Exam không có trường này | [KH] mục 3 | Thêm `PassScore` vào Exam |
| 7 | [KH] AttemptAnswer chỉ có một `SelectedOptionId` (chính [KH] đã cảnh báo) | [KH] cảnh báo | Thêm bảng nối AttemptAnswerOption, nếu không TC-EXM-010 sẽ fail |
| 8 | [KH] chưa có bài giải tham khảo, đề xuất xóa, log xóa, upload đề, TKB | [YC] | Thêm entity tương ứng; [KH] cũng chưa giao các phần này cho thành viên nào, nhóm cần phân công |
| 9 | [KH] để mở quy tắc chấm câu nhiều đáp án | Giả định khớp chính xác | Nhóm chốt rồi ghi vào báo cáo |
