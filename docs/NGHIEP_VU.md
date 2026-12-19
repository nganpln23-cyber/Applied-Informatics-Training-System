# Nghiệp vụ – Hệ thống đào tạo Tin học ứng dụng

Tài liệu mô tả các luồng nghiệp vụ chính và bảng phân quyền. Mọi quy tắc dưới đây đều được kiểm tra ở **backend**
(service / controller): giao diện chỉ ẩn nút cho gọn, còn gọi thẳng URL vẫn bị chặn (404, AccessDenied hoặc thông báo lỗi).

Vai trò: **Admin** (quản trị viên), **GV** (giảng viên), **HV** (học viên).

## 1. Quy trình duyệt đề thi (B5)

### 1.1. Trạng thái

```mermaid
stateDiagram-v2
    [*] --> Nhap: Admin giao GV soạn (cách 1)\nhoặc GV / Admin tự tạo (cách 2)
    Nhap: Nháp
    ChoDuyet: Chờ duyệt
    DaDuyet: Đã duyệt
    TuChoi: Bị từ chối
    PhatHanh: Đã phát hành

    Nhap --> ChoDuyet: Người soạn gửi duyệt\n(đề phải có câu hỏi hợp lệ)
    ChoDuyet --> Nhap: Người soạn rút lại
    ChoDuyet --> DaDuyet: Admin / GV được giao duyệt\n(không phải người soạn)
    ChoDuyet --> TuChoi: Từ chối\n(bắt buộc lý do ≥ 5 ký tự)
    TuChoi --> ChoDuyet: Sửa rồi gửi lại
    DaDuyet --> PhatHanh: Chỉ Admin, chọn ≥ 1 lớp đang mở
    DaDuyet --> Nhap: Mở lại để sửa (phải duyệt lại)
    PhatHanh --> DaDuyet: Admin gỡ phát hành\n(giữ kết quả đã làm)
    Nhap --> [*]: Xoá (chưa có lượt làm)
    TuChoi --> [*]: Xoá (chưa có lượt làm)
```

### 1.2. Hai cách tạo đề và duyệt thay

```mermaid
sequenceDiagram
    autonumber
    actor A as Admin
    actor G as GV soạn đề
    actor R as GV duyệt thay
    participant S as Hệ thống

    alt Cách 1 – Admin giao soạn đề
        A->>S: Giao soạn đề (chọn GV, hạn nộp)
        S-->>G: Đề Nháp xuất hiện trong "Đề thi" của GV
    else Cách 2 – GV đề xuất
        G->>S: Tạo đề (ngẫu nhiên theo ma trận / chọn thủ công / đính kèm PDF, DOCX)
    end
    G->>S: Gửi duyệt
    S->>S: Kiểm tra nội dung đề, ghi lịch sử
    opt Admin giao người duyệt thay
        A->>S: Chọn GV duyệt thay (không được là người soạn)
        S-->>R: Đề xuất hiện ở "Đề cần duyệt"
    end
    alt Đạt
        R->>S: Duyệt (Admin hoặc GV được giao)
    else Chưa đạt
        R->>S: Từ chối + lý do
        S-->>G: Hiện lý do, GV sửa và gửi lại
    end
    A->>S: Phát hành cho lớp (chỉ Admin)
    S-->>S: HV của lớp thấy đề và làm bài
```

Quy tắc chính:
- **Người soạn không tự duyệt.** "Người soạn" là GV được giao (cách 1) hoặc người tạo đề (cách 2). Quy tắc này áp dụng cả khi Admin tự upload đề.
- Mỗi bước ghi một dòng `ExamReviewHistory` (ai, lúc nào, trạng thái trước / sau, ghi chú, lý do) và một dòng nhật ký hệ thống.
- Không phát hành cho lớp đã khoá. HV chỉ thấy đề được phát hành cho lớp mình đang học.

## 2. Khoá và xoá (B7)

### 2.1. Khoá lớp và khoá học viên – dữ liệu được giữ nguyên

```mermaid
flowchart TD
    A([Lớp học]) --> B{Chế độ khoá}
    B -->|Tự động| C{Hôm nay > ngày kết thúc?}
    C -->|Có| L[Lớp ĐÃ KHOÁ]
    C -->|Không| O[Lớp ĐANG MỞ]
    B -->|Admin khoá tay| L
    B -->|Admin mở tay| O
    O --> D{HV bị khoá riêng trong lớp?}
    D -->|Có| RO[HV chỉ xem]
    D -->|Không| W[HV học, làm bài, nộp bài bình thường]
    L --> RO
    RO --> R1[Xem lớp, thời khoá biểu, đề, kết quả, bài đã nộp]
    RO --> R2[Server chặn: bắt đầu thi, lưu đáp án, nộp bài thực hành]
    R2 --> R3[Bài thi đang làm dở: chỉ chấm các câu đã lưu trước khi khoá]
```

### 2.2. Xoá học viên thêm nhầm – chỉ Admin, xoá mềm

```mermaid
sequenceDiagram
    autonumber
    actor G as GV phụ trách lớp
    actor A as Admin
    participant S as Hệ thống

    alt GV đề xuất
        G->>S: Gửi đề xuất xoá HV (bắt buộc lý do)
        S-->>A: Đề xuất ở mục "Đề xuất xoá học viên"
        alt Đồng ý
            A->>S: Duyệt (xác nhận)
            S->>S: Xoá mềm ghi danh (IsDeleted, người xoá, lý do, thời điểm)
        else Không đồng ý
            A->>S: Từ chối (bắt buộc ghi chú)
        end
    else Admin xoá trực tiếp
        A->>S: Xoá HV khỏi lớp (xác nhận + lý do ≥ 5 ký tự)
        S->>S: Xoá mềm ghi danh
    end
    S->>S: Ghi nhật ký hệ thống
    S-->>S: HV không còn thấy lớp; bài làm, kết quả cũ vẫn được giữ trong CSDL
```

- GV **không** xoá được HV (gọi thẳng URL xoá của Admin sẽ bị chuyển tới AccessDenied).
- Xoá chỉ áp dụng cho **ghi danh** (HV thêm nhầm vào lớp). Tài khoản và dữ liệu học tập không bị xoá.
- Khoá khác xoá: khoá vẫn giữ HV trong lớp ở chế độ chỉ xem, có thể mở khoá lại.

## 3. Đáp án tham khảo của đề luyện tập (B6)

```mermaid
flowchart LR
    GV[GV tạo bài + đáp án\nchữ hoặc file] --> SET[Đề luyện tập]
    SET -->|Giao cho lớp:\nngày mở, hạn nộp,\nchế độ mở đáp án| AS[Lượt giao]
    AS --> HV{HV thuộc lớp?\nghi danh chưa bị xoá}
    HV -->|Không| X[404 – không thấy bài]
    HV -->|Có| M{Chế độ mở đáp án}
    M -->|Ngay| OK[Xem / tải đáp án]
    M -->|Sau hạn nộp| D{Đã quá hạn?}
    M -->|Sau khi chấm| G{Bài của HV đã chấm?}
    M -->|Từ ngày| F{Đã tới ngày?}
    M -->|Không mở| NO[Không xem được]
    D -->|Có| OK
    G -->|Có| OK
    F -->|Có| OK
    D -->|Chưa| NO
    G -->|Chưa| NO
    F -->|Chưa| NO
```

File đáp án nằm trong `App_Data` (ngoài `wwwroot`), nên không có link công khai. Mỗi lượt tải đều qua action kiểm tra quyền.

## 4. Bảng phân quyền

Ký hiệu: ✔ được phép · ✖ bị chặn ở backend · ◐ được phép có điều kiện (ghi trong ngoặc).

| Chức năng | Admin | GV | HV |
|---|---|---|---|
| Quản lý người dùng, môn học, chủ đề | ✔ | ✖ | ✖ |
| Tạo / sửa lớp, thời khoá biểu, phân GV | ✔ | ✖ | ✖ |
| Xem lớp | ✔ (mọi lớp) | ◐ (chỉ lớp mình dạy) | ◐ (chỉ lớp mình học) |
| Thêm HV vào lớp | ✔ | ◐ (lớp mình, lớp chưa khoá) | ✖ |
| Khoá / mở khoá lớp | ✔ | ✖ | ✖ |
| Khoá / mở khoá HV trong lớp | ✔ | ✖ | ✖ |
| Xoá HV khỏi lớp (xoá mềm) | ✔ | ✖ (chỉ gửi đề xuất) | ✖ |
| Duyệt / từ chối đề xuất xoá HV | ✔ | ✖ | ✖ |
| Ngân hàng câu hỏi trắc nghiệm | ✔ | ✔ | ✖ |
| Tạo đề thi (ngẫu nhiên / thủ công / upload) | ✔ | ✔ | ✖ |
| Giao GV soạn đề | ✔ | ✖ | ✖ |
| Gửi duyệt / rút lại đề | ◐ (đề mình soạn) | ◐ (đề mình soạn) | ✖ |
| Duyệt / từ chối đề | ◐ (không phải đề mình soạn) | ◐ (được Admin giao duyệt thay, không phải đề mình) | ✖ |
| Giao người duyệt thay | ✔ | ✖ | ✖ |
| Phát hành / gỡ phát hành đề cho lớp | ✔ | ✖ | ✖ |
| Làm bài thi | ✖ | ✖ | ◐ (đề phát hành cho lớp mình; lớp và HV chưa bị khoá) |
| Xem kết quả bài thi của mình | – | – | ✔ (kể cả khi lớp đã khoá) |
| Ngân hàng bài thực hành Word / Excel / PPT | ✔ (xem, dùng) | ✔ (xem, dùng; sửa bài mình tạo) | ✖ |
| Tạo / sửa đề luyện tập | ✔ | ◐ (sửa đề mình tạo) | ✖ |
| Giao đề luyện tập cho lớp | ✔ (mọi lớp đang mở) | ◐ (lớp mình dạy, đang mở) | ✖ |
| Làm / nộp bài thực hành | ✖ | ✖ | ◐ (bài của đề giao cho lớp mình, đã mở, chưa quá hạn, lớp và HV chưa bị khoá) |
| Chấm bài thực hành | ✖ (chỉ xem tiến độ) | ◐ (bài mình tạo, hoặc bài nộp của HV lớp mình) | ✖ |
| Tải đáp án tham khảo | – | – | ◐ (HV của lớp, theo chế độ mở đáp án) |
| Thống kê học tập | – | ◐ (chỉ HV của các lớp mình dạy) | ◐ (tiến độ của chính mình) |
| Nhật ký hệ thống, sử dụng AI | ✔ | ✖ | ✖ |
