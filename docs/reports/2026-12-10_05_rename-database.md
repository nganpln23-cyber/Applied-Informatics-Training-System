# Báo cáo 05 — Đổi tên database mặc định cho ngắn gọn

- **Ngày:** 2026-12-10
- **Người thực hiện:** quocvinh10102005-debug
- **Nhánh:** `integration/all-members`

## Đã sửa gì
Trong `AppliedInformaticsTraining.Web/appsettings.json`, connection string `DefaultConnection`:
- Trước: `Database=aspnet-AppliedInformaticsTraining-8ddb9032-0b5c-4019-aa0e-48c46b26bb18` (tên tự sinh của template Visual Studio)
- Sau: `Database=AppliedInformaticsTraining`

Server vẫn là `(localdb)\mssqllocaldb`. Không đổi code và migration.

## Thay đổi theo từng thành viên

| Thành viên | Đã sửa gì | Ảnh hưởng |
|---|---|---|
| Member 1 | Không sửa code (file `appsettings.json` dùng chung) | Lần chạy tới, app tự tạo database mới `AppliedInformaticsTraining` |
| Member 2 | Không sửa | Như trên |
| Member 3 | Sửa `appsettings.json` | Như trên |
| Member 4 | Không sửa | Như trên. Đây cũng là cách bỏ database cũ còn migration cũ của M4 |
| Member 5 | Không sửa | Như trên |

## Lưu ý cho mọi người
- Database mới được tạo tự động khi chạy app (migration và dữ liệu mẫu). **Dữ liệu trong database tên cũ không tự chuyển sang.** Database cũ vẫn còn trên máy; ai không cần nữa thì xoá trong SQL Server Object Explorer.
- Ai dùng SQL Server khác LocalDB thì đặt connection string bằng `dotnet user-secrets`, không sửa `appsettings.json`.

## Kiểm thử
Chạy app với cấu hình mặc định: database `AppliedInformaticsTraining` được tạo tự động, trang chủ trả về 200.
