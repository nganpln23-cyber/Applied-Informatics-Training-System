# Báo cáo – Đưa mật khẩu tài khoản demo vào repo để cả nhóm chạy thử

- Ngày: 2026-12-21
- Người thực hiện: nganpln23-cyber
- Nhánh: `integration/all-members`
- Commit: `7e4100d` (cấu hình và tài liệu), báo cáo này commit ngay sau.
- Yêu cầu: cập nhật lại mật khẩu và push để mọi người clone về là chạy và đăng nhập được.

## Tài khoản demo (chỉ dùng ở môi trường Development)

| Vai trò | Tài khoản | Mật khẩu |
|---|---|---|
| Quản trị viên | `admin` | `Admin@123` |
| Giảng viên | `instructor1` | `Demo@123` |
| Học viên | `learner1` | `Demo@123` |

## Thay đổi theo từng thành viên

| Thành viên | Thay đổi |
|---|---|
| M1 identity-admin | `appsettings.Development.json` có lại `Seed:Admin:Password` và `Seed:DemoPassword` |
| M2 question-bank | Không sửa |
| M3 practice-exam | Không sửa |
| M4 practical-submission | Không sửa |
| M5 progress-ai-analytics | Không sửa |

## File

- Sửa: `AppliedInformaticsTraining.Web/appsettings.Development.json`, `README.md` (mục 3), `CLAUDE.md`, `docs/BUGS.md` (BUG-011 mở lại).
- Mới: báo cáo này.

## Kiểm thử

- Clone sạch, database LocalDB mới, không dùng User Secrets hay biến môi trường `Seed__*`: đăng nhập được cả 3 tài khoản, vào đúng trang của từng vai trò.
- **TC-SEC-007 Fail** (đã chạy lại): test này cấm mật khẩu trong repo, nên fail là hệ quả trực tiếp của thay đổi. Không sửa hay nới lỏng test. Các test khác chưa chạy lại.

## Lưu ý cho cả nhóm

- Repo đang public nên ai cũng xem được các mật khẩu này. Không dùng chúng trên bản deploy.
- Tài khoản đã có trong database giữ mật khẩu cũ. Nếu không đăng nhập được: bỏ `Seed:Admin:Password` và `Seed:DemoPassword` khỏi User Secrets (nếu đã đặt), rồi tạo lại database demo trên máy mình.
- Connection string trong repo vẫn là LocalDB. Máy dùng SQL Express thì đặt `ConnectionStrings:DefaultConnection` bằng User Secrets.

## Việc còn lại

- Nhóm quyết định TC-SEC-007: chấp nhận ngoại lệ cho mật khẩu demo, hoặc quay lại User Secrets trước khi nộp bài.
