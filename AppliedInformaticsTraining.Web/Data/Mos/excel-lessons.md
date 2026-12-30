@topic MOS 1. Trang tính và sổ tính
# Bài thi MOS Excel gồm những gì? | Năm nhóm kỹ năng, khác biệt giữa Associate và Expert, thứ tự nên học.
### Hai cấp bài thi
- **Excel Associate (MO-210)**: thao tác cơ bản, định dạng, bảng, hàm thông dụng, biểu đồ.
- **Excel Expert (MO-211)**: hàm tra cứu và điều kiện nâng cao, PivotTable, macro, phân tích dữ liệu.
Cả hai làm trong **50 phút**, đạt từ **700/1000**. Người mới nên thi Associate trước.
### Năm nhóm kỹ năng Associate
1. Trang tính và sổ tính: nhập tệp, di chuyển, in ấn, tuỳ chọn hiển thị.
2. Ô và vùng dữ liệu: dán đặc biệt, định dạng, đặt tên vùng, sparkline.
3. Bảng (Table): tạo, lọc, sắp xếp, hàng tổng.
4. Công thức và hàm: địa chỉ ô, 20 hàm được nêu tên hoặc cần dùng.
5. Biểu đồ: tạo, sửa, định dạng, alt text.
### Bộ hàm Associate cần thuộc
- **Tính toán**: SUM, AVERAGE, MAX, MIN
- **Đếm**: COUNT, COUNTA, COUNTBLANK
- **Điều kiện**: IF
- **Mảng**: SORT, UNIQUE, SEQUENCE, RANDBETWEEN
- **Chữ**: LEFT, RIGHT, MID, UPPER, LOWER, LEN, CONCAT, TEXTJOIN
VLOOKUP, SUMIF, COUNTIF thuộc cấp Expert, nhưng vẫn nên học vì dùng nhiều khi đi làm.
### Mẹo làm bài
- Đề nói "dùng hàm" thì phải viết hàm. Gõ sẵn kết quả sẽ không được tính.
- Xem kỹ đang ở **sheet** nào trước khi làm.
- Đề ghi "không thay đổi định dạng" thì dùng **Fill Without Formatting** khi kéo công thức.

# Nhập dữ liệu, di chuyển và liên kết | From Text/CSV, Name Box, Go To, Find và hyperlink.
### Nhập dữ liệu từ tệp văn bản
![](mos-excel-import)
1. **Data > From Text/CSV**, chọn tệp `.csv` hoặc `.txt`.
2. Xem trước, chọn đúng dấu ngăn ở **Delimiter** và bảng mã **65001: Unicode (UTF-8)** nếu chữ Việt bị lỗi.
3. Bấm **Load**, hoặc **Load To** để đặt vào ô có sẵn.
Lấy dữ liệu từ trang web: **Data > From Web**.
### Di chuyển nhanh
- **Name Box** (ô bên trái thanh công thức): gõ `D50` hoặc tên vùng rồi Enter.
- `Ctrl + G` hoặc `F5`: hộp thoại Go To. **Special** chọn ô trống, ô có công thức...
- `Ctrl + Home`: về ô A1. `Ctrl + End`: tới ô cuối có dữ liệu.
- `Ctrl + mũi tên`: nhảy tới mép vùng dữ liệu.
### Tìm kiếm
`Ctrl + F` mở Find. Bấm **Options** để chọn tìm trong cả sổ tính (**Within: Workbook**) và tìm theo công thức, giá trị hoặc nhận xét (**Look in**).
### Hyperlink
Chọn ô, `Ctrl + K`. Có thể dẫn tới trang web, tệp khác, ô trong sổ tính (**Place in This Document**) hoặc địa chỉ email. **ScreenTip** là dòng chữ hiện khi rê chuột.
### Tự luyện kiểu MOS
**Yêu cầu:** Di chuyển tới vùng tên DoanhThu và xoá nội dung của vùng đó.
**Cách làm:** bấm mũi tên ở **Name Box**, chọn DoanhThu, nhấn `Delete`.

# Hiển thị và in trang tính | Freeze Panes, Show Formulas, header/footer, Print Area, Print Titles, Scale to Fit.
### Cố định hàng, cột
![](mos-excel-freeze)
**View > Freeze Panes**:
- **Freeze Top Row**: giữ hàng 1.
- **Freeze First Column**: giữ cột A.
- **Freeze Panes**: giữ mọi hàng **phía trên** và mọi cột **bên trái** ô đang chọn.
Muốn giữ hàng 1 đến 3 và cột A, chọn ô **B4** rồi bấm Freeze Panes.
### Xem công thức và nhiều cửa sổ
- **Formulas > Show Formulas**, phím tắt **Ctrl + `** (phím ngay dưới Esc): hiện công thức thay cho kết quả.
- **View > New Window** rồi **Arrange All**: xem hai phần của sổ tính cạnh nhau.
- **View > Split**: chia một cửa sổ thành các khung cuộn riêng.
### Trang in
Thẻ **Page Layout**:
1. **Print Area > Set Print Area**: chỉ in vùng đã chọn.
2. **Print Titles**: chọn hàng lặp lại ở đầu mỗi trang (**Rows to repeat at top**).
3. **Scale to Fit**: **Width** = 1 page để mọi cột nằm trên một trang.
4. **Orientation**, **Margins**, **Size**.
### Header và footer
**Insert > Header & Footer**. Đầu trang có ba ô trái, giữa, phải. Chèn **Page Number**, **Sheet Name**, **Current Date** bằng nút trên thẻ, không gõ tay.
### Hoàn thiện sổ tính
- **File > Info**: thuộc tính, **Inspect Workbook**, **Check Accessibility**.
- **File > Export** hoặc **Save As**: `.xlsx`, `.pdf`, `.csv`. Tệp `.csv` chỉ lưu một sheet và mất định dạng.
- **Comment** dùng để trao đổi, có ô trả lời. **Note** là ghi chú đơn, không có trả lời.
### Tự luyện kiểu MOS
**Yêu cầu:** Đặt để hàng 1 xuất hiện trên mọi trang in.
**Cách làm:** **Page Layout > Print Titles**, ô **Rows to repeat at top** nhập `$1:$1`, OK. Freeze Top Row chỉ có tác dụng trên màn hình.

@topic MOS 2. Ô và vùng dữ liệu
# Nhập nhanh và dán đặc biệt | Auto Fill, Paste Special, chèn xoá ô, SEQUENCE và RANDBETWEEN.
### Auto Fill
Kéo ô vuông nhỏ ở góc dưới bên phải (**fill handle**).
- Nhập hai ô đầu (5, 10) rồi kéo để có dãy 5, 10, 15...
- **Bấm đúp** để điền xuống hết vùng dữ liệu bên cạnh.
- **Auto Fill Options** sau khi kéo: **Copy Cells**, **Fill Series**, **Fill Formatting Only**, **Fill Without Formatting**.
### Paste Special
![](mos-excel-paste)
Sao chép rồi nhấn `Ctrl + Alt + V`:
1. **Values**: chỉ dán kết quả, bỏ công thức.
2. **Formats**: chỉ dán định dạng.
3. **Column widths**: chỉ dán độ rộng cột.
4. **Transpose**: đổi hàng thành cột.
5. **Operation**: cộng, trừ, nhân, chia với dữ liệu có sẵn.
### Chèn và xoá
- Chuột phải tiêu đề hàng hoặc cột, chọn **Insert** hoặc **Delete**. Có thể chọn nhiều hàng để chèn nhiều hàng.
- Xoá ô lẻ: chọn **Shift cells left** hoặc **Shift cells up**.
- Phím `Delete` chỉ xoá **nội dung**, không xoá ô.
### Tạo dữ liệu bằng hàm
- `=SEQUENCE(10)`: mười số 1 đến 10 theo cột.
- `=SEQUENCE(5,3,100,10)`: 5 hàng, 3 cột, bắt đầu 100, bước 10.
- `=RANDBETWEEN(1,100)`: số nguyên ngẫu nhiên từ 1 đến 100, đổi mỗi lần tính lại.
Muốn giữ số ngẫu nhiên cố định, sao chép rồi dán **Values**.
### Tự luyện kiểu MOS
**Yêu cầu:** Chép vùng A1:D1 sang F1 theo chiều dọc.
**Cách làm:** chọn A1:D1, `Ctrl + C`, chọn F1, **Paste Special > Transpose**, OK.

# Định dạng ô và đặt tên vùng | Canh lề, định dạng số, Cell Styles, xoá định dạng, tên vùng, nhóm sheet.
### Canh lề và gộp ô
- **Merge & Center**: gộp và canh giữa. **Merge Across**: gộp riêng từng hàng.
- **Wrap Text**: tự xuống dòng trong ô. Xuống dòng bằng tay: `Alt + Enter`.
- **Orientation**: xoay chữ. **Increase Indent**: thụt chữ.
Khi gộp nhiều ô có dữ liệu, chỉ giá trị ở ô **trên cùng bên trái** được giữ.
### Định dạng số
![](mos-excel-format)
Mở bằng `Ctrl + 1`:
- **Number**: số chữ số thập phân, dấu ngăn hàng nghìn.
- **Currency** và **Accounting**: tiền tệ. Accounting canh thẳng ký hiệu tiền ở mép ô.
- **Percentage**: 0,25 hiện thành 25%.
- **Date**: các kiểu ngày.
Định dạng chỉ đổi cách hiển thị, giá trị trong ô vẫn giữ nguyên. Thấy `#####` nghĩa là cột quá hẹp.
### Cell Styles và xoá định dạng
- **Home > Cell Styles**: kiểu có sẵn như Good, Bad, Heading 1, Total.
- **Home > Clear**: **Clear Formats** xoá định dạng, **Clear Contents** xoá nội dung, **Clear All** xoá cả hai.
### Đặt tên vùng
1. Chọn vùng, gõ tên vào **Name Box**, nhấn Enter.
2. Hoặc **Formulas > Define Name**, **Create from Selection** để lấy tên từ tiêu đề.
3. **Name Manager** để sửa, xoá.
Tên không có dấu cách và không bắt đầu bằng số. Dùng trong công thức: `=SUM(DoanhThu)`.
### Nhóm nhiều sheet
Giữ `Ctrl` và bấm các thẻ sheet để nhóm. Mọi thao tác nhập, định dạng áp dụng cho cả nhóm. Làm xong nhớ chuột phải, chọn **Ungroup Sheets**.
### Tự luyện kiểu MOS
**Yêu cầu:** Đặt tên DonGia cho vùng C2:C20.
**Cách làm:** chọn C2:C20, bấm vào **Name Box**, gõ `DonGia`, nhấn Enter.

# Sparkline và định dạng có điều kiện | Tóm tắt dữ liệu bằng hình ngay trong ô.
### Sparkline
![](mos-excel-sparkline)
Sparkline là biểu đồ nhỏ nằm trong một ô.
1. Chọn ô đặt sparkline, **Insert > Sparklines**, chọn **Line**, **Column** hoặc **Win/Loss**.
2. Nhập **Data Range**, bấm OK.
3. Thẻ **Sparkline**: đánh dấu **High Point**, **Low Point**, **Markers**.
Phím Delete không xoá được sparkline, dùng **Sparkline > Clear**.
### Conditional Formatting
**Home > Conditional Formatting**:
- **Highlight Cells Rules**: lớn hơn, nhỏ hơn, giữa, chứa chữ, trùng lặp.
- **Top/Bottom Rules**: Top 10, trên trung bình.
- **Data Bars**, **Color Scales**, **Icon Sets**: thanh dữ liệu, dải màu, biểu tượng.
### Xoá quy tắc
**Conditional Formatting > Clear Rules**: chọn **from Selected Cells** hoặc **from Entire Sheet**.
Bấm Clear Formats cũng xoá luôn quy tắc ở các ô đã chọn, nhưng mất cả định dạng khác.
### Tự luyện kiểu MOS
**Yêu cầu:** Tô nổi bật các điểm lớn hơn 8 trong C2:C30 bằng nền xanh chữ xanh đậm.
**Cách làm:** chọn C2:C30, **Conditional Formatting > Highlight Cells Rules > Greater Than**, nhập 8, chọn **Green Fill with Dark Green Text**.

@topic MOS 3. Bảng dữ liệu
# Tạo và quản lý Table | Table khác vùng thường thế nào, Total Row, đổi kiểu, đổi lại thành vùng.
### Vì sao dùng Table?
- Thêm hàng mới, công thức và định dạng tự mở rộng.
- Có sẵn nút lọc ở tiêu đề.
- Công thức dễ đọc: `=SUM(BanHang[Thành tiền])`.
Tạo bằng `Ctrl + T` hoặc **Insert > Table**, đánh dấu **My table has headers**.
### Thẻ Table Design
![](mos-excel-table)
1. **Table Name**: đổi tên bảng.
2. **Total Row**: thêm hàng tổng, bấm mũi tên trong ô để chọn Sum, Average, Count...
3. **Banded Rows**, **First Column**: tuỳ chọn kiểu.
4. **Table Styles**: đổi màu cả bảng.
5. **Convert to Range**: trả về vùng thường, vẫn giữ màu.
### Thêm, xoá hàng cột của bảng
- Nhấn `Tab` ở ô cuối cùng để thêm hàng.
- Chuột phải: **Insert > Table Rows Above**, **Delete > Table Rows**.
Xoá **Table Rows** chỉ xoá trong bảng. Xoá cả hàng của sheet có thể làm mất dữ liệu bên cạnh.
### Tự luyện kiểu MOS
**Yêu cầu:** Dùng tính năng của bảng để hiện điểm trung bình ở cuối cột Điểm, không gõ công thức.
**Cách làm:** chọn một ô trong bảng, **Table Design > Total Row**, ở ô cuối cột Điểm chọn **Average**.

# Lọc và sắp xếp | Filter theo giá trị, điều kiện, sắp xếp nhiều cột.
### Lọc
Bấm mũi tên ở tiêu đề cột:
- Bỏ chọn **Select All**, chọn giá trị cần xem.
- **Number Filters**: Greater Than, Between, Top 10.
- **Text Filters**: Contains, Begins With.
- **Date Filters**: This Month, Before, After.
Lọc chỉ **ẩn** hàng, không xoá dữ liệu. Bỏ lọc bằng **Data > Clear**.
### Sắp xếp nhiều cột
![](mos-excel-sort)
**Data > Sort**:
1. **Sort by**: cột chính.
2. **Add Level**: thêm cột phụ, dùng khi cột chính bằng nhau.
3. **Sort On**: theo giá trị, màu ô, màu chữ.
4. **Order**: tăng, giảm hoặc **Custom List** (Thứ Hai, Thứ Ba...).
### Lỗi thường gặp
- Chỉ chọn một cột rồi sắp xếp: dữ liệu các cột lệch nhau. Chọn **Expand the selection**.
- Quên **My data has headers**: hàng tiêu đề bị sắp lẫn.
### Tự luyện kiểu MOS
**Yêu cầu:** Sắp xếp bảng theo Lớp (A đến Z), trong mỗi lớp theo Điểm từ cao xuống thấp.
**Cách làm:** **Data > Sort**, Sort by Lớp, A to Z, **Add Level**, Then by Điểm, Largest to Smallest, OK.

@topic MOS 4. Công thức và hàm
# Địa chỉ ô: tương đối, tuyệt đối, hỗn hợp | Dấu $ và phím F4, tham chiếu bảng, tham chiếu sheet khác.
### Ba kiểu địa chỉ
![](mos-excel-reference)
- `B2` tương đối: chép đi đâu thì đổi theo.
- `$B$2` tuyệt đối: không đổi.
- `$B2` khoá cột, `B$2` khoá hàng: hỗn hợp.
Đang gõ địa chỉ, nhấn `F4` để chuyển lần lượt giữa bốn dạng.
### Ví dụ tính thuế
Đơn giá ở cột B, thuế suất ở ô F1. Công thức ở C2: `=B2*$F$1`.
Kéo xuống C3 thành `=B3*$F$1`. Nếu quên dấu $, C3 sẽ thành `=B3*F2` và ra kết quả sai.
### Bảng cửu chương với địa chỉ hỗn hợp
Số nhân ở hàng 1 (B1:J1) và cột A (A2:A10). Công thức ở B2: `=$A2*B$1`, kéo sang phải rồi kéo xuống là đủ bảng.
### Tham chiếu có cấu trúc và sheet khác
- Trong Table: `=[@[Số lượng]]*[@[Đơn giá]]`. Dấu `@` nghĩa là hàng hiện tại.
- Cả cột: `=SUM(BanHang[Thành tiền])`.
- Sheet khác: `=Thang1!B5`. Tên có dấu cách: `='Tháng 1'!B5`.
### Tự luyện kiểu MOS
**Yêu cầu:** Ở D2:D20, tính thành tiền sau khi giảm theo tỉ lệ ở ô H1.
**Cách làm:** D2 gõ `=C2*(1-$H$1)`, bấm đúp fill handle.

# Hàm tính toán, đếm và IF | SUM, AVERAGE, MAX, MIN, COUNT, COUNTA, COUNTBLANK, IF.
### Nhóm tính toán
- `=SUM(B2:B10)` tính tổng. Phím tắt `Alt + =`.
- `=AVERAGE(B2:B10)` trung bình, **bỏ qua ô trống** nhưng tính ô có số 0.
- `=MAX(B2:B10)` lớn nhất, `=MIN(B2:B10)` nhỏ nhất.
Nhiều vùng cách nhau bằng dấu phẩy: `=SUM(B2:B10,D2:D10)`. Máy đặt vùng Việt Nam thường dùng dấu **chấm phẩy** `;`.
### Nhóm đếm
![](mos-excel-count)
- `COUNT`: đếm ô có **số** (kể cả ngày).
- `COUNTA`: đếm ô **không trống**, gồm cả chữ.
- `COUNTBLANK`: đếm ô **trống**.
Đếm số học viên theo cột tên thì dùng COUNTA, vì tên là chữ.
### Hàm IF
Cú pháp: `=IF(điều kiện, giá trị nếu đúng, giá trị nếu sai)`
- `=IF(C2>=5,"Đạt","Chưa đạt")`
- `=IF(B2="","Thiếu","Đủ")`
Chữ đặt trong dấu ngoặc kép, số thì không. Phép so sánh: `=`, `<>`, `>`, `<`, `>=`, `<=`.
### Các lỗi thường gặp
- `#NAME?`: gõ sai tên hàm hoặc quên ngoặc kép quanh chữ.
- `#DIV/0!`: chia cho 0 hoặc ô trống.
- `#VALUE!`: tính toán với chữ.
- `#REF!`: ô được tham chiếu đã bị xoá.
### Tự luyện kiểu MOS
**Yêu cầu:** Ở E2, dùng hàm hiện "Thưởng" nếu D2 lớn hơn 100, ngược lại để trống.
**Cách làm:** `=IF(D2>100,"Thưởng","")`.

# Hàm xử lý chữ | LEFT, RIGHT, MID, UPPER, LOWER, LEN, CONCAT, TEXTJOIN.
### Cắt chữ
![](mos-excel-text)
Ô A2 chứa mã `THVP-2026-015`:
- `=LEFT(A2,4)` cho `THVP`
- `=RIGHT(A2,3)` cho `015`
- `=MID(A2,6,4)` cho `2026`: bắt đầu từ ký tự thứ 6, lấy 4 ký tự.
Kết quả là **chữ**. Cần số để tính toán thì bọc bằng `VALUE`.
### Đổi kiểu chữ và đếm ký tự
- `=UPPER(A2)` viết hoa hết, `=LOWER(A2)` viết thường hết.
- `=LEN(A2)` đếm ký tự, tính cả dấu cách.
Ngoài đề Associate còn có `PROPER` viết hoa chữ đầu mỗi từ, `TRIM` xoá dấu cách thừa.
### Ghép chữ
- `=CONCAT(A2," ",B2)` ghép liền các phần, dấu cách phải tự thêm.
- `=TEXTJOIN(", ",TRUE,A2:C2)` ghép với dấu ngăn chung. `TRUE` nghĩa là bỏ qua ô trống.
- `=A2&" "&B2` là cách viết tắt bằng toán tử `&`.
### Khi nào dùng TEXTJOIN?
Khi có nhiều ô và cùng một dấu ngăn. Đề hay viết: "Ghép họ, đệm, tên, cách nhau bằng dấu cách, bỏ qua ô trống". Câu này cần `=TEXTJOIN(" ",TRUE,A2:C2)`.
### Tự luyện kiểu MOS
**Yêu cầu:** Lấy hai ký tự đầu của mã ở B2 và viết hoa.
**Cách làm:** `=UPPER(LEFT(B2,2))`. Excel tính hàm bên trong trước.

# Hàm mảng SORT và UNIQUE | Công thức trả về nhiều ô, vùng tràn và lỗi #SPILL!.
### Công thức tràn
![](mos-excel-spill)
Trong Microsoft 365, một công thức có thể trả nhiều kết quả và tự tràn xuống các ô bên dưới. Chỉ cần gõ ở **ô đầu tiên**.
Nếu có ô nào trong vùng tràn đang chứa dữ liệu, Excel báo `#SPILL!`. Xoá ô đó là được.
### UNIQUE
- `=UNIQUE(B2:B50)`: mỗi giá trị chỉ xuất hiện một lần.
- `=UNIQUE(B2:B50,FALSE,TRUE)`: chỉ các giá trị xuất hiện **đúng một lần**.
### SORT
Cú pháp: `=SORT(vùng, cột sắp xếp, thứ tự)`
- `=SORT(A2:C20)`: tăng dần theo cột đầu.
- `=SORT(A2:C20,3,-1)`: giảm dần theo cột thứ 3.
Dữ liệu gốc không thay đổi, khác với lệnh Data > Sort.
### Kết hợp
`=SORT(UNIQUE(B2:B50))` cho danh sách không trùng, xếp theo thứ tự.
Tham chiếu cả vùng tràn bằng dấu `#`: `=COUNTA(E2#)` đếm số kết quả.
### Tự luyện kiểu MOS
**Yêu cầu:** Ở H2, tạo danh sách các phòng ban không trùng từ cột C (C2:C100).
**Cách làm:** `=UNIQUE(C2:C100)`, nhấn Enter.

@topic MOS 5. Biểu đồ
# Tạo và chỉnh biểu đồ | Chọn loại biểu đồ, chart sheet, thêm chuỗi, đổi hàng cột, thành phần, alt text.
### Chọn loại biểu đồ
- **Column / Bar**: so sánh giữa các mục.
- **Line**: xu hướng theo thời gian.
- **Pie**: tỉ lệ của các phần trong một tổng, chỉ một chuỗi số liệu.
- **Scatter**: quan hệ giữa hai đại lượng số.
### Tạo biểu đồ
1. Chọn vùng dữ liệu **gồm cả tiêu đề**, không chọn hàng tổng.
2. **Insert > Charts**, chọn loại. `Alt + F1` tạo nhanh trên cùng sheet.
3. `F11` tạo biểu đồ trên **chart sheet** riêng.
Biểu đồ có sẵn muốn chuyển sang sheet riêng: **Chart Design > Move Chart > New sheet**.
### Thành phần biểu đồ
![](mos-excel-chart)
**Chart Design > Add Chart Element**, hoặc dấu **+** cạnh biểu đồ:
1. **Chart Title**: tên biểu đồ.
2. **Axis Titles**: tên trục.
3. **Data Labels**: số liệu trên cột.
4. **Legend**: chú giải.
5. **Gridlines**: đường lưới.
### Sửa dữ liệu và kiểu
- **Switch Row/Column**: đổi hàng thành chuỗi và ngược lại.
- **Select Data > Add**: thêm chuỗi mới. Hoặc kéo khung màu quanh vùng dữ liệu.
- **Quick Layout**, **Chart Styles**, **Change Colors**: bố cục, kiểu và màu có sẵn.
- **Format > Alt Text**: mô tả cho trình đọc màn hình.
### Tự luyện kiểu MOS
**Yêu cầu:** Biểu đồ đang hiện các tháng làm chú giải. Hãy cho các tháng nằm trên trục ngang.
**Cách làm:** chọn biểu đồ, **Chart Design > Switch Row/Column**.

@topic MOS 6. Bộ hàm nâng cao (Expert)
# Hàm tính theo điều kiện | COUNTIF, SUMIF, AVERAGEIF và bản nhiều điều kiện.
### Một điều kiện
![](mos-excel-sumif)
- `=COUNTIF(vùng, điều kiện)`: `=COUNTIF(B2:B20,"Hà Nội")`
- `=SUMIF(vùng điều kiện, điều kiện, vùng tính tổng)`: `=SUMIF(B2:B20,"Hà Nội",C2:C20)`
- `=AVERAGEIF(...)`: cùng cú pháp với SUMIF, tính trung bình.
### Cách viết điều kiện
- Lớn hơn 100: `">100"`
- Lớn hơn giá trị ở ô F1: `">"&F1`
- Khác rỗng: `"<>"`
- Bắt đầu bằng "Ng": `"Ng*"`. Dấu `*` thay cho nhiều ký tự, `?` thay cho một ký tự.
### Nhiều điều kiện
Các hàm có đuôi **S** nhận nhiều cặp vùng và điều kiện. Mọi điều kiện phải cùng đúng.
- `=COUNTIFS(B2:B20,"Hà Nội",C2:C20,">100")`
- `=SUMIFS(D2:D20,B2:B20,"Hà Nội",C2:C20,">100")`
**Lưu ý:** ở SUMIFS, AVERAGEIFS vùng tính nằm **đầu tiên**, ngược với SUMIF.
### MAXIFS và MINIFS
`=MAXIFS(D2:D20,B2:B20,"K12")`: điểm cao nhất của lớp K12. Vùng tính cũng nằm đầu tiên.

# Hàm logic nâng cao | IF lồng nhau, IFS, SWITCH, AND, OR, NOT, LET.
### IF lồng nhau
Xếp loại: `=IF(C2>=8,"Giỏi",IF(C2>=6.5,"Khá",IF(C2>=5,"Trung bình","Yếu")))`
Xét từ mức cao xuống thấp. Đảo thứ tự, ví dụ xét `>=5` trước, thì người 9 điểm cũng thành "Trung bình".
### IFS và SWITCH
- `=IFS(C2>=8,"Giỏi",C2>=6.5,"Khá",C2>=5,"Trung bình",TRUE,"Yếu")`: `TRUE` cuối cùng nhận mọi trường hợp còn lại.
- `=SWITCH(B2,"W","Word","E","Excel","P","PowerPoint","Khác")`: so một ô với nhiều giá trị.
### AND, OR, NOT
- `=IF(AND(B2>=5,C2>=5),"Đậu","Rớt")`: cả hai cùng đúng.
- `=IF(OR(B2="A",C2="A"),"Ưu tiên","")`: chỉ cần một điều kiện đúng.
- `=NOT(D2>10)`: đảo kết quả.
### LET
LET đặt tên cho kết quả trung gian để không tính lại:
`=LET(tb,AVERAGE(B2:D2),IF(tb>=5,tb,"Học lại"))`

# Hàm tra cứu | VLOOKUP, HLOOKUP, XLOOKUP, INDEX và MATCH.
### VLOOKUP
![](mos-excel-vlookup)
`=VLOOKUP(giá trị tìm, bảng, số thứ tự cột, FALSE)`
Ví dụ: `=VLOOKUP(E2,$A$2:$C$10,3,FALSE)` tìm mã ở E2 trong cột A, trả về cột thứ 3.
- Cột tìm phải là cột **đầu tiên** của bảng.
- `FALSE` là khớp chính xác. `TRUE` hoặc bỏ trống là khớp gần đúng và cần dữ liệu xếp tăng dần.
- Khoá bảng bằng `$` trước khi kéo công thức.
### HLOOKUP
Giống VLOOKUP nhưng tìm ở **hàng đầu tiên** và trả về theo số thứ tự **hàng**.
### XLOOKUP
`=XLOOKUP(giá trị tìm, cột tìm, cột trả về, "Không có")`
- Tìm được cả cột nằm bên trái.
- Mặc định khớp chính xác.
- Tham số thứ tư là chữ hiện ra khi không tìm thấy, thay cho lỗi `#N/A`.
### INDEX và MATCH
- `=MATCH("SP03",A2:A10,0)`: SP03 nằm ở vị trí thứ mấy.
- `=INDEX(C2:C10,4)`: giá trị thứ 4 của vùng.
- Kết hợp: `=INDEX(C2:C10,MATCH("SP03",A2:A10,0))`.
Cặp này dùng được trên mọi phiên bản Excel, còn XLOOKUP cần Microsoft 365 hoặc Excel 2021 trở lên.

# Hàm ngày tháng và tài chính | TODAY, NOW, WEEKDAY, WORKDAY, PMT, NPER.
### Ngày hiện tại
- `=TODAY()`: ngày hôm nay. `=NOW()`: ngày và giờ.
Cả hai tự cập nhật khi tính lại. Cần ngày cố định thì nhấn `Ctrl + ;`.
### Thứ và ngày làm việc
- `=WEEKDAY(A2,2)`: thứ trong tuần, với kiểu 2 thì Thứ Hai là 1 và Chủ nhật là 7.
- `=WORKDAY(A2,10)`: ngày sau 10 ngày làm việc, bỏ qua Thứ Bảy, Chủ nhật.
- `=WORKDAY(A2,10,H2:H5)`: bỏ thêm các ngày lễ ghi ở H2:H5.
### Ngày là một con số
Excel lưu ngày thành số thứ tự, nên trừ hai ngày được số ngày cách nhau: `=B2-A2`. Nếu kết quả hiện thành ngày, đổi định dạng ô sang **General**.
### Trả góp
`=PMT(lãi suất mỗi kỳ, số kỳ, số tiền vay)`
Vay 120 triệu, lãi 12% một năm, trả trong 24 tháng: `=PMT(12%/12,24,120000000)`.
Kết quả **âm** vì là tiền chi ra. `NPER` tính ngược lại số kỳ cần trả.
