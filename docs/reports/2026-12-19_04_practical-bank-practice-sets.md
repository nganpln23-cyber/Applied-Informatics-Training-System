# Báo cáo 04 – Ngân hàng bài thực hành, đề luyện tập, đáp án tham khảo theo lớp (GĐ5)

- **Ngày:** 19/12/2026
- **Người thực hiện:** nganpln23-cyber (máy Thành viên 3)
- **Nhánh:** `integration/all-members`
- **Commit:** `feat(practical): shared Word/Excel/PowerPoint bank, practice sets assigned to classes, class-checked solutions`
- **Yêu cầu gốc:** B3 (ngân hàng thực hành chia Word / PPT / Excel, seed 50 + 50 + 50), B4 (đề luyện tập lấy từ ngân hàng thực hành), B6 (đáp án tham khảo chỉ HV của lớp tải được, mở theo thời điểm cấu hình, không có link công khai)

## 1. Đã làm

### Ngân hàng bài thực hành
- Thêm `PracticalExercises.OfficeApp` (Word / Excel / PowerPoint) và `SolutionNote` (đáp án tham khảo dạng chữ). Migration tự gán ứng dụng cho bài cũ theo tên môn học.
- Form tạo / sửa bài thực hành của GV có thêm ô "Ứng dụng" và "Đáp án tham khảo".
- Trang **Ngân hàng bài thực hành** (`/Admin/PracticeSets/Bank`, `/Instructor/PracticeSets/Bank`):
  - Số bài theo từng ứng dụng.
  - Lọc theo ứng dụng / chủ đề / từ khoá.
  - Ngân hàng dùng chung cho mọi GV và Admin. Sửa / xoá bài vẫn chỉ người tạo được làm (như cũ).
- Seed `PracticalBankSeeder`: **50 Word + 50 Excel + 50 PowerPoint** bài, gắn vào chủ đề của môn tương ứng.
  - Mỗi bài có đề bài từng bước, checklist chấm điểm tổng đúng 10 điểm (455 tiêu chí) và gợi ý giải.
  - Chỉ có nội dung chữ, không có file (đúng phương án đã duyệt).

### Đề luyện tập (`PracticeSets`)
- Tạo đề bằng cách chọn tối đa 50 bài từ ngân hàng. Bộ chọn bài lọc được theo ứng dụng / chữ và có bộ đếm.
- Giao đề cho lớp (`PracticeAssignments`) với các tham số:
  - Ngày mở đề, hạn nộp (có thể để trống).
  - **Chế độ mở đáp án:** ngay / sau hạn nộp / sau khi bài được chấm / từ ngày cụ thể / không mở.
- Quy tắc kiểm tra ở service:

| Thao tác | Ai | Ràng buộc |
|---|---|---|
| Tạo đề | GV, Admin | ≥ 1 bài, ≤ 50 bài, bài phải còn trong ngân hàng (chủ đề / môn đang hoạt động) |
| Sửa / xoá đề | Người tạo hoặc Admin | Xoá chỉ khi chưa giao cho lớp nào |
| Giao đề | GV phụ trách lớp, Admin (mọi lớp) | Không giao cho lớp đã khoá; hạn nộp phải sau giờ mở; "từ ngày" bắt buộc có ngày; "sau hạn nộp" bắt buộc có hạn. Giao lại cho cùng lớp thì cập nhật ngày / chế độ |
| Gỡ đề khỏi lớp | GV phụ trách lớp, Admin | Bài học viên đã nộp vẫn được giữ |
| Xem tiến độ & chấm | GV phụ trách lớp, Admin (chỉ xem) | Ma trận học viên × bài; bấm vào ô để chấm và quay lại đúng trang tiến độ |

- GV phụ trách lớp chấm được bài nộp cho đề đã giao cho lớp mình, kể cả khi bài do người khác tạo (trước đây chỉ người tạo bài mới chấm được). File bài nộp cũng được kiểm tra theo quy tắc này.

### Phía học viên (`/PracticalTask`)
- Chỉ thấy các đề luyện tập đã giao cho lớp mình (ghi danh chưa bị xoá). Mỗi đề hiển thị lớp, ngày mở, hạn nộp, chế độ mở đáp án và trạng thái từng bài.
- Mở trực tiếp một bài không thuộc đề của lớp mình, hoặc bài chưa tới giờ mở, trả về **404**.
- **Nộp bài bị chặn ở server** khi đã quá hạn, lớp đã khoá hoặc học viên bị khoá. Trang chỉ còn chế độ xem và hiển thị lý do.
- **Đáp án tham khảo (B6):**
  - Hiện / tải theo chế độ của lượt giao.
  - Khi tải file `Sample`, server kiểm tra lại quyền: chưa đủ điều kiện thì trả 403.
  - File nằm trong App_Data nên không có link công khai.
- Trang chi tiết bài có nút điều hướng Quay lại (`_NavButtons`), badge ứng dụng và badge hạn nộp.

### Khác
- Menu: Admin "Đề luyện tập"; GV "Đề luyện tập"; học viên "Đề luyện tập thực hành".
- Nhật ký hệ thống (có nhãn tiếng Việt) ghi các thao tác tạo / sửa / xoá / giao / gỡ đề.
- `docs/ERD.md` bổ sung mục 4 (ngân hàng, đề luyện tập, lượt giao).
- Migration `20261219093641_AddPracticeSetsAndOfficeApp`: thêm 2 cột vào `PracticalExercises` và 3 bảng mới. Không đổi dữ liệu cũ ngoài việc gán `OfficeApp`.

## 2. Thay đổi theo từng thành viên

| Thành viên | Thay đổi |
|---|---|
| M1 – identity-admin | `UiIcons.cs` (menu), `ViText.cs` (nhãn audit) |
| M2 – question-bank | Không sửa |
| M3 – practice-exam | Mới: `PracticeSet.cs`, `PracticeSetConfiguration.cs`, `PracticeSetService` + `PracticalAccessService`, `PracticeSetsControllerBase` + controller Admin / Instructor, view `Views/Shared/PracticeSets/*`, `practice-set-form.js`, `PracticalBankSeeder`, migration |
| M4 – practical-submission | `PracticalExercise` (+`OfficeApp`, `SolutionNote`), `PracticalConfiguration`, `PracticalViewModels`. View Create / Edit (ô ứng dụng + đáp án) và Grade (quay lại trang tiến độ). `PracticalExercisesController`: GV lớp được chấm và tải bài nộp. `PracticalTaskController` + view học viên: chỉ bài của lớp, chặn nộp, mở đáp án theo lượt giao |
| M5 – progress-ai-analytics | Không sửa (kết quả chấm vẫn ghi vào tiến độ qua `IProgressService` như cũ) |

## 3. Kiểm thử (DB riêng `AIT_Claude_Test`, đã drop và tạo lại từ đầu)

- Build: 0 lỗi. Migration chạy trên DB cũ (gán `OfficeApp` cho bài cũ) và trên DB trắng.
- Seed: 150 bài (50 / 50 / 50), 455 tiêu chí, mọi bài tổng 10 điểm. Có 2 đề luyện tập: K02 đang mở, K01 đã khoá.
- GV / Admin: mọi trang mới trả 200; trang ngân hàng hiển thị đúng 50 / 50 / 50. Học viên vào `/Instructor/PracticeSets` bị chuyển tới AccessDenied.
- Phân quyền giao đề:
  - instructor2 giao cho K02 (không phải lớp mình) → "Bạn chỉ giao đề cho lớp mình phụ trách".
  - instructor1 sửa đề của instructor2 → 404.
  - Gỡ lượt giao ở lớp người khác → bị chặn.
  - instructor2 xem tiến độ lớp của instructor1 → 404.
- Ràng buộc giao đề:
  - Lớp đã khoá → bị chặn.
  - "Từ ngày" thiếu ngày → bị chặn.
  - Hạn nộp trước giờ mở → bị chặn.
  - Giao hợp lệ với ngày mở trong tương lai → học viên thấy "Chưa mở", mở trực tiếp bài trả 404.
  - Xoá đề đang giao → bị chặn. Gỡ khỏi lớp rồi xoá → thành công.
  - Tạo đề rỗng → báo "Hãy chọn ít nhất một bài thực hành".
- Học viên:
  - learner1 thấy đề K02 ("Đang mở") và đề K01 ("Chỉ xem").
  - learner6 (không thuộc lớp nào) không thấy đề nào; mở bài và nộp bài đều trả 404.
  - Bài không thuộc đề nào → 404.
  - Nộp bài ở đề của lớp đã khoá → bị chặn kèm thông báo.
  - Nộp bài hợp lệ (K02) → "Đã nộp".
- Đáp án:
  - Trước khi chấm, tải `Sample` → bị chặn (403 → AccessDenied); trang hiện "Đáp án tham khảo mở sau khi bài của bạn được chấm".
  - Sau khi chấm, gợi ý giải hiện ra.
  - Đề K01 ở chế độ "sau hạn nộp" (đã quá hạn) → đáp án hiện ngay.
- Chấm bài:
  - instructor1 chấm bài của bài do admin tạo thông qua trang tiến độ, rồi quay lại đúng trang tiến độ.
  - `returnUrl` trỏ ra ngoài site bị bỏ qua.
  - instructor2 mở trang chấm / tải file bài nộp → 404.
- Admin sửa danh sách bài của đề → thành công, có ghi audit.
- Trang cũ (học viên, Admin, GV) đều trả 200. Log không có exception.

## 4. Còn lại / lưu ý

- Admin chưa có màn hình sửa từng bài thực hành trong ngân hàng (CRUD bài vẫn ở khu GV, như M4 thiết kế). Admin xem được ngân hàng và dùng bài để tạo đề luyện tập.
- Trang "Bài nộp" theo bài (`Submissions`) của M4 vẫn chỉ dành cho người tạo bài. GV lớp chấm qua trang "Tiến độ" của lượt giao.
- Bài thực hành nộp ngoài đề luyện tập (luồng cũ "mọi bài đang hoạt động") đã bị thay bằng luồng theo lớp. Học viên chưa vào lớp nào sẽ không thấy bài thực hành nào (đúng yêu cầu B2 / B6).
- GĐ6 tiếp theo: áp dụng quyền theo lớp cho đề thi (học viên chỉ thấy đề phát hành cho lớp mình, chặn làm bài khi lớp / học viên bị khoá) và viết `docs/NGHIEP_VU.md`.
