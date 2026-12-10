# Báo cáo 03 — Xoá commit "Nguyen Van A" khỏi `develop` và nhánh Member 4

- **Ngày:** 2026-12-10
- **Người thực hiện:** quocvinh10102005-debug
- **Loại thay đổi:** viết lại lịch sử 2 nhánh + force-push

## Lý do
Commit `2aa1c9a` ("update", tác giả `Nguyen Van A <emailcuaban@gmail.com>`, email mẫu) chỉ đổi tiêu đề trang chủ thành "hello everyone". Đây là commit thử nghiệm, không có chức năng. Nó nằm trên `develop` và ở đáy nhánh `feature/practical-submission`.

## Quyết định về nhánh `develop`
`develop` **được giữ lại** vì theo kế hoạch (`docs/Project_Plan.html`, mục Git workflow) đây là nhánh gộp các feature trước khi đưa lên `main`. Chỉ commit thử nghiệm bị xoá, nên giờ `develop` = `main`.

## Thay đổi theo từng thành viên

| Thành viên | Nhánh | Hash cũ → mới | Đã sửa gì |
|---|---|---|---|
| Chung | `develop` | `2aa1c9a` → `cd0d148` (= `main`) | Bỏ commit "Nguyen Van A" |
| Member 1 | `feature/identity-admin` | không đổi | Không sửa |
| Member 2 | `feature/question-bank` | không đổi | Không sửa |
| Member 3 | `feature/practice-exam` | không đổi | Không sửa |
| Member 4 (HongHanh-software) | `feature/practical-submission` | `40a57a4` → `15f193d` | Bỏ commit "Nguyen Van A" ở đáy nhánh. Commit của HongHanh giữ nguyên tác giả, ngày giờ và code. Chỉ mất dòng "hello everyone" (PR #1 tự cập nhật) |
| Member 5 | `feature/progress-ai-analytics` | không đổi | Không sửa |

## Việc cần làm
- **Member 4 (HongHanh):** `git fetch --all --prune` rồi `git checkout feature/practical-submission`, rồi `git reset --hard origin/feature/practical-submission`. Nếu "Nguyen Van A" là tên git trên máy bạn thì hãy đặt lại: `git config --global user.name "HongHanh-software"` và `git config --global user.email "hhanh23092005@gmail.com"`.
- **Ai đã có `develop` trên máy:** `git checkout develop` rồi `git reset --hard origin/develop`.
