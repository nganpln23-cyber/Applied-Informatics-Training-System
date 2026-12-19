# Báo cáo GĐ12 – Trò chơi ôn tập và thi nhanh có xếp hạng

- Ngày: 2026-12-19
- Người thực hiện: nganpln23-cyber
- Nhánh: integration/all-members (làm lại từ GĐ11, commit `2e6e299`, vì bản GĐ12 trước bị mất)

## Thay đổi theo từng thành viên

| Thành viên | Thay đổi |
|---|---|
| M1 identity-admin | Menu: Admin và GV thêm "Trò chơi ôn tập", "Xếp hạng thi nhanh"; học viên thêm "Trò chơi ôn tập", "Thi nhanh & xếp hạng". 3 icon mới (puzzle, zap, trophy). Nhật ký có tên tiếng Việt cho 3 thao tác mới |
| M2 question-bank | Không sửa code. Seed demo thêm 6 câu một đáp án cho chủ đề Word đầu tiên và 6 câu cho chủ đề Excel đầu tiên (chỉ khi chủ đề có ít hơn 5 câu) để đủ câu thi nhanh |
| M3 practice-exam | Thi nhanh dùng câu hỏi một đáp án đã công bố của chủ đề; chấm trên máy chủ, không gửi `IsCorrect` xuống trình duyệt |
| M4 practical-submission | Không sửa |
| M5 progress-ai-analytics | Kết quả thi nhanh ghi vào tiến độ qua `IProgressService.RecordQuestionResultsAsync` (nguồn Practice). Lịch sử chơi trò chơi lưu ở `StudyGamePlays` |

## Chi tiết

- Migration `AddStudyGamesAndQuickQuiz`, gồm 4 bảng mới (không sửa bảng cũ):
  - `StudyGames`: chủ đề, dạng, tên, mô tả, công bố hay nháp, người soạn.
  - `StudyGameItems`: thứ tự, nội dung (`Prompt`), đáp án (`Answer`), `IsTrue` (cho đúng/sai).
  - `StudyGamePlays`: mỗi lượt chơi; lưu số đúng, tổng, thời gian và các dòng đã chấm (JSON), nên vẫn xem lại được sau khi trò chơi bị sửa.
  - `QuickQuizRuns`: mỗi lượt thi nhanh; danh sách câu, giờ bắt đầu, giờ nộp, đáp án, điểm.
- 5 dạng trò chơi (`/Admin/StudyGames`, `/Instructor/StudyGames`):
  - Flashcard: lật thẻ (Space), "Đã nhớ" (→) / "Chưa nhớ" (←). Hết thẻ thì tự nộp.
  - Ghép cặp: bấm vế trái rồi vế phải; mỗi cặp một màu; bấm lại để gỡ. 3–12 cặp, không trùng.
  - Điền khuyết: mỗi câu đúng một chỗ trống `___` (3 dấu gạch dưới trở lên được chuẩn hoá); nhiều đáp án cách nhau `|`; chấm không phân biệt hoa thường và khoảng trắng thừa.
  - Đúng / Sai: có thể kèm giải thích, hiện sau khi nộp.
  - Sắp xếp: nhập các bước theo đúng thứ tự; học viên nhận bản xáo trộn (không bao giờ trùng thứ tự đúng), kéo thả hoặc dùng ↑ ↓.
  - Form soạn đổi nhãn cột và hướng dẫn theo dạng; thêm, xoá, đổi thứ tự dòng; dòng trống bị bỏ qua. Trang chi tiết có số lượt chơi, số học viên và tỉ lệ đúng trung bình.
- Phân quyền giống bài học lý thuyết: GV chỉ sửa / xoá trò chơi của mình; bản nháp chỉ người soạn và Admin thấy; Admin sửa được tất cả.
- Học viên (`/StudyGames`): chỉ thấy trò chơi đã công bố của chủ đề thuộc môn của lớp đang mở (giống chế độ luyện tập: lớp hoặc học viên bị khoá thì không chơi được). Đáp án ghép cặp, điền khuyết, đúng/sai, sắp xếp không gửi xuống trình duyệt; máy chủ chấm và lưu.
- Thi nhanh (`/QuickQuiz`):
  - Tối đa 10 câu ngẫu nhiên của chủ đề (cần ít nhất 5 câu một đáp án đã công bố), 12 giây mỗi câu.
  - Giờ bắt đầu lưu trên máy chủ: tải lại trang không được thêm giờ; mở lại khi còn giờ thì làm tiếp lượt cũ.
  - Chọn đáp án là sang câu tiếp; phím 1–4 để chọn nhanh; trả lời hết thì tự nộp; hết giờ tự nộp.
  - Điểm = 100 × số câu đúng + thưởng thời gian (tối đa 2 điểm cho mỗi giây còn lại, nhân tỉ lệ câu đúng).
  - Nộp sau khi hết giờ quá 5 giây thì không được tính điểm. Nộp lần hai giữ kết quả lần đầu.
  - Bảng xếp hạng: lượt tốt nhất của mỗi học viên trong các lớp của mình cùng môn; bằng điểm thì ai ít thời gian hơn đứng trên; cùng điểm và cùng thời gian thì cùng hạng. Hiện top 10 và hạng của bản thân nếu ngoài top.
  - GV xem xếp hạng cả lớp mình dạy theo từng chủ đề; Admin xem mọi lớp.
- Cuối bài học lý thuyết có thêm nút "Chơi ôn tập".
- Seed `StudyGameSeeder` (chỉ chạy khi chưa có trò chơi nào): 6 trò chơi đã công bố (Word: flashcard, đúng/sai, sắp xếp; Excel: ghép cặp, điền khuyết; PowerPoint: đúng/sai).

## File mới
- `Models/StudyGame.cs`, `Data/Configurations/StudyGameConfiguration.cs`, `Data/StudyGameSeeder.cs`
- `Services/Interfaces/IStudyGameServices.cs`, `Services/Implementations/StudyGameService.cs`, `QuickQuizService.cs`
- `Controllers/StudyGamesController.cs`, `QuickQuizController.cs`, `StudyGamesManageControllerBase.cs`, `Areas/{Admin,Instructor}/Controllers/StudyGamesController.cs`
- `ViewModels/StudyGames/*`, `Views/StudyGames/*`, `Views/QuickQuiz/*`, `Views/Shared/StudyGames/*`
- `wwwroot/js/study-game.js`, `study-game-editor.js`, `quick-quiz.js`
- Migration `20261219141915_AddStudyGamesAndQuickQuiz`

## File sửa
`ApplicationDbContext.cs` (4 DbSet), `Program.cs` (2 service), `DbInitializer.cs` (seed), `UiIcons.cs` (menu, icon), `ViText.cs` (nhật ký), `_LessonReader.cshtml` (nút chơi ôn tập), `components.css`.

## Kiểm thử (DB test `AIT_GD12_Test`, trình duyệt thật)
- Khởi động: migration chạy, seed 6 trò chơi và 12 câu thi nhanh, không có lỗi trong log.
- learner1:
  - Flashcard: lật thẻ, 4 "đã nhớ" + 2 "chưa nhớ", tự nộp → 4/6, 67%, bảng chi tiết đúng.
  - Sắp xếp: xếp đúng 4 bước → 4/4.
  - Đúng/Sai: chọn "Đúng" cả 4 câu → 2/4, hiện giải thích ở câu sai.
  - Thi nhanh Word: 8 câu, 96 giây, HTML trang làm bài không chứa `IsCorrect`. Đúng 4/8 trong 9 giây → 400 + 87 = 487 điểm (khớp công thức), hạng 1, ghi "Kỷ lục mới".
- instructor1: form điền khuyết thiếu `___` bị từ chối với thông báo đúng dòng; `_____` được chuẩn hoá thành `___`; đáp án `Ctrl+B | Ctrl + B` lưu thành 2 đáp án. Trang xếp hạng lớp K02 hiện đúng học viên và điểm.
- Lỗi phát hiện và đã sửa trong lúc test: tham số action tên `answers` trùng tiền tố với trường `Answers[..]` nên đáp án đúng/sai, điền khuyết, ghép cặp bị bỏ trống → đổi tên tham số.

## Còn lại
- Kiểm thử tự động cho phần chấm điểm (đang làm cùng bộ test case `TEST_CASES.md`).
