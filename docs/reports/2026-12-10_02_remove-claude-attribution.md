# Báo cáo 02 — Xoá dòng "Co-Authored-By: Claude" khỏi lịch sử git

- **Ngày:** 2026-12-10
- **Người thực hiện:** quocvinh10102005-debug
- **Loại thay đổi:** viết lại lịch sử (chỉ đổi nội dung commit message) + force-push tất cả nhánh

## Lý do
3 commit trên `main` của Member 5 (nganpln23-cyber) có dòng `Co-Authored-By: Claude ...`, nên GitHub hiện "Claude" trong danh sách contributor.

## Đã làm gì
- Xoá dòng `Co-Authored-By: Claude` trong message của 3 commit:
  - `8b3f7a4` → refactor: rename project to Applied Informatics Training and restructure solution
  - `1d4ea70` → docs: update repository URL after renaming to Applied-Informatics-Training-System
  - `1691d2b` → chore: remove AppliedInformaticsTraining.Tests project
- **Không đổi code**: nội dung file (tree) của cả 7 nhánh giống hệt trước khi viết lại (đã kiểm tra). Tác giả, email và ngày giờ của mọi commit giữ nguyên.
- Vì các commit này là gốc chung, **mã hash của mọi commit phía sau đều đổi** → đã force-push (có `--force-with-lease`) 7 nhánh.
- Backup toàn bộ repo trước khi sửa: `D:\web nang cao\backup-before-rewrite-2026-12-10.bundle` (trên máy của Member 3).

## Ảnh hưởng tới từng thành viên

| Thành viên | Nhánh | Hash cũ → mới | Nội dung code |
|---|---|---|---|
| Chung | `main` | `1691d2b` → `cd0d148` | Không đổi |
| Chung | `develop` | `02d12ad` → `2aa1c9a` | Không đổi |
| Member 1 (chan325-ndc) | `feature/identity-admin` | `bbe3462` → `8f6bfdc` | Không đổi (PR #2 tự cập nhật) |
| Member 2 (Thinhhh) | `feature/question-bank` | `59e9556` → `84f0ccd` | Không đổi |
| Member 3 (quocvinh10102005-debug) | `feature/practice-exam` | `2caa727` → `a1b5d4a` | Không đổi |
| Member 4 (HongHanh-software) | `feature/practical-submission` | `1e087c0` → `40a57a4` | Không đổi (PR #1 tự cập nhật) |
| Member 5 (nganpln23-cyber) | `feature/progress-ai-analytics` | `9acb15a` → `6b49ef0` | Không đổi; 3 commit trên `main` không còn dòng Claude |

## Mỗi thành viên PHẢI làm trên máy mình (trước khi commit tiếp)

Nếu **chưa có thay đổi nào chưa push**:
```bash
git fetch --all --prune
git checkout <nhánh-của-bạn>
git reset --hard origin/<nhánh-của-bạn>
git branch -f main origin/main      # và develop nếu có
```

Nếu **đang có commit chưa push** (tạo sau hash cũ): chuyển chúng sang lịch sử mới
```bash
git fetch --all --prune
git rebase --onto origin/<nhánh-của-bạn> <hash-cũ-của-nhánh> <nhánh-của-bạn>
```

**Không** dùng `git pull` bình thường hoặc `git push --force` từ bản cũ — sẽ đưa lại các commit có dòng Claude.

## Lưu ý
- GitHub có thể vẫn hiện "Claude" trong trang Contributors một thời gian do cache, và commit cũ vẫn mở được bằng hash trực tiếp cho tới khi GitHub dọn dẹp.
- Từ nay không thêm dòng `Co-Authored-By: Claude` khi commit (đã ghi vào `CLAUDE.md`).
