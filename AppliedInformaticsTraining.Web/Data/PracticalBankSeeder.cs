using AppliedInformaticsTraining.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Data;

/// <summary>
/// Practical bank seed (B3): 50 Word + 50 Excel + 50 PowerPoint exercises, as text instructions with a grading
/// checklist, a reference solution note, a starter file (Data/PracticalStarters) and a time limit. Also two demo practice sets assigned to the demo classes.
/// Runs with the demo data and only once (marker: an exercise titled "W01. ...").
/// Line format: topic index (inside the module) | title | steps separated by ';' | solution hint.
/// Every step becomes one grading criterion; the points add up to 10.
/// </summary>
public static class PracticalBankSeeder
{
    private static readonly string[] Word =
    [
        "0|Định dạng đoạn văn giới thiệu|Đặt font Times New Roman cỡ 13 cho toàn văn bản;Căn đều hai bên các đoạn;Giãn dòng 1.5 lines;Thụt đầu dòng đoạn đầu 1 cm|Home > Font; Home > Paragraph > Indents and Spacing (Special: First line 1 cm, Line spacing 1.5).",
        "0|Chữ cái lớn đầu đoạn (Drop Cap)|Tạo Drop Cap 3 dòng cho đoạn đầu;Đổi font chữ Drop Cap thành Cambria;Khoảng cách tới chữ 0.2 cm|Insert > Drop Cap > Drop Cap Options (Lines to drop: 3, Distance from text: 0.2 cm).",
        "0|Chia cột báo|Chia phần thân bài thành 2 cột;Có đường kẻ giữa hai cột;Khoảng cách giữa cột 0.8 cm;Tiêu đề vẫn giữ một cột|Chọn phần thân > Layout > Columns > More Columns (Two, Line between, Spacing 0.8 cm, Apply to: Selected text).",
        "0|Danh sách đánh số nhiều cấp|Tạo danh sách 3 cấp 1. / 1.1. / 1.1.1.;Cấp 2 thụt vào 0.75 cm;Áp dụng cho toàn bộ mục lục nội dung|Home > Multilevel List > Define New Multilevel List; dùng Tab / Shift+Tab để đổi cấp.",
        "0|Bullet bằng ký hiệu tùy chọn|Tạo bullet bằng ký hiệu ✓ trong Wingdings;Màu bullet xanh dương;Áp dụng cho 5 dòng yêu cầu|Home > Bullets > Define New Bullet > Symbol (Wingdings) > Font (Color).",
        "0|Tab dừng và dấu dẫn|Đặt tab phải tại 15 cm có dấu dẫn chấm;Gõ 5 dòng mục lục thủ công dùng tab;Số trang thẳng hàng bên phải|Home > Paragraph > Tabs (Tab stop 15 cm, Alignment Right, Leader 2).",
        "0|Khung viền và nền đoạn văn|Đóng khung đoạn ghi chú viền đôi 1.5 pt;Tô nền đoạn màu xám nhạt;Khoảng cách chữ tới viền 4 pt|Home > Borders > Borders and Shading (Setting Box, Style double, Shading Gray 10%, Options).",
        "0|Tìm và thay thế có định dạng|Thay mọi từ \"máy tính\" thành \"Máy tính\" in đậm;Thay hai dấu cách liên tiếp thành một;Báo cáo số lần thay trong ghi chú cuối bài|Ctrl+H > More > Format > Font (Bold); Find: hai dấu cách, Replace: một dấu cách, Replace All.",
        "0|Chữ nghệ thuật WordArt|Chèn tiêu đề bằng WordArt;Hiệu ứng Transform kiểu Arch;Căn giữa trang và Wrap Top and Bottom|Insert > WordArt; Shape Format > Text Effects > Transform; Wrap Text > Top and Bottom.",
        "0|Chỉ số trên, chỉ số dưới|Gõ công thức H2O, CO2 dùng Subscript;Gõ x2 + y2 = r2 dùng Superscript;Gõ 3 đơn vị m2, m3, cm2|Home > Font > Subscript (Ctrl+=) / Superscript (Ctrl+Shift+=).",
        "0|Định dạng ký tự nâng cao|Giãn khoảng cách ký tự tiêu đề Expanded 3 pt;Tiêu đề viết hoa Small caps;Gạch chân kiểu sóng cho từ khóa|Home > Font dialog > Advanced (Spacing Expanded 3 pt); Font > Effects > Small caps; Underline style.",
        "0|Sao chép định dạng|Định dạng đoạn mẫu: đậm, nghiêng, màu đỏ;Dùng Format Painter áp dụng cho 4 đoạn khác;Các đoạn có định dạng giống hệt đoạn mẫu|Home > Format Painter (nháy đúp để dùng nhiều lần).",
        "0|Ngắt trang và ngắt đoạn|Mỗi chương bắt đầu ở trang mới bằng Page Break;Chèn Section Break Next Page trước phụ lục;Phụ lục đặt hướng giấy ngang|Insert > Page Break; Layout > Breaks > Next Page; Layout > Orientation > Landscape (Apply to This section).",
        "0|Căn lề trang theo chuẩn văn bản hành chính|Lề trên 2 cm, dưới 2 cm;Lề trái 3 cm, lề phải 1.5 cm;Khổ giấy A4|Layout > Margins > Custom Margins; Layout > Size > A4.",
        "0|Chèn ký hiệu đặc biệt|Chèn ký hiệu ©, ®, ™ vào chân văn bản;Chèn ký hiệu → giữa các bước quy trình;Chèn ký hiệu ☎ trước số điện thoại|Insert > Symbol > More Symbols (Special Characters / Wingdings).",
        "0|Highlight và màu chữ|Tô highlight vàng cho 3 thuật ngữ chính;Đổi màu chữ đỏ cho các cảnh báo;Không tô highlight phần còn lại|Home > Text Highlight Color; Home > Font Color.",
        "0|Chữ chạy quanh hình|Chèn một ảnh minh họa;Wrap Text kiểu Square;Ảnh nằm bên phải đoạn thứ hai;Cỡ ảnh rộng 5 cm giữ tỷ lệ|Insert > Pictures; Picture Format > Wrap Text > Square; Size (Lock aspect ratio).",
        "1|Tạo Style tiêu đề riêng|Tạo style \"TieuDe1\" dựa trên Heading 1;Font Arial 16 đậm màu xanh đậm;Áp dụng cho 4 tiêu đề chương|Home > Styles > Create a Style > Modify (Based on Heading 1, Format > Font).",
        "1|Sửa style Normal|Sửa style Normal: Times New Roman 13;Spacing After 6 pt;Toàn bộ văn bản tự cập nhật theo style|Home > Styles > Normal (chuột phải) > Modify.",
        "1|Mục lục tự động|Gán Heading 1/2 cho các tiêu đề;Chèn mục lục tự động ở trang 2;Mục lục hiển thị 2 cấp;Cập nhật mục lục sau khi sửa tiêu đề|References > Table of Contents > Custom Table of Contents (Show levels 2); Update Table.",
        "1|Đánh số chương theo Heading|Liên kết danh sách đa cấp với Heading 1 và Heading 2;Heading 1 dạng Chương 1;Heading 2 dạng 1.1|Multilevel List > Define New Multilevel List > More > Link level to style.",
        "1|Lưu mẫu văn bản (Template)|Tạo văn bản có logo và style sẵn;Lưu dưới dạng Word Template .dotx;Tạo văn bản mới từ template đó|File > Save As > Word Template (*.dotx); File > New > Personal.",
        "1|Header và Footer khác nhau trang đầu|Header có tên đơn vị, căn trái;Trang đầu không có header;Footer có số trang dạng Trang X / Y|Insert > Header; Header & Footer > Different First Page; Page Number > Page X of Y.",
        "1|Số trang theo từng phần|Phần mở đầu đánh số i, ii, iii;Phần nội dung đánh số từ 1;Hai phần nối bằng Section Break|Layout > Breaks > Next Page; Page Number > Format Page Numbers (Number format, Start at 1); bỏ Link to Previous.",
        "1|Chú thích chân trang|Chèn 3 Footnote giải thích thuật ngữ;Chú thích đánh số 1, 2, 3;Font chú thích cỡ 10|References > Insert Footnote; sửa style Footnote Text.",
        "1|Chú thích hình và danh mục hình|Chèn Caption \"Hình 1\" cho 3 hình;Tạo danh mục hình ở cuối văn bản;Danh mục có số trang|References > Insert Caption; References > Insert Table of Figures.",
        "1|Tham chiếu chéo|Chèn câu \"xem Hình 2\" dạng Cross-reference;Chèn tham chiếu tới Heading mục 2.1;Bấm vào tham chiếu nhảy đúng vị trí|References > Cross-reference (Reference type Figure / Heading).",
        "1|Trích dẫn và tài liệu tham khảo|Thêm 3 nguồn tài liệu kiểu APA;Chèn trích dẫn trong nội dung;Tạo danh mục tài liệu tham khảo cuối bài|References > Style APA > Insert Citation > Add New Source; Bibliography.",
        "1|Bìa văn bản|Chèn trang bìa có sẵn (Cover Page);Điền tiêu đề, tác giả, ngày;Bìa không đánh số trang|Insert > Cover Page; Different First Page.",
        "1|Watermark|Chèn watermark chữ \"BẢN NHÁP\";Watermark nằm chéo, màu xám nhạt;Xuất hiện ở mọi trang|Design > Watermark > Custom Watermark (Text, Diagonal, Semitransparent).",
        "1|Trộn thư (Mail Merge)|Tạo nguồn dữ liệu 5 học viên trong Excel;Chèn các trường Họ tên, Lớp vào thư mời;Hoàn tất trộn ra 5 thư riêng|Mailings > Start Mail Merge > Letters > Select Recipients > Insert Merge Field > Finish & Merge.",
        "1|Trộn thư tạo nhãn|Dùng Mail Merge loại Labels;Mỗi nhãn có Họ tên và Địa chỉ;In ra trang nhãn 2 cột|Mailings > Start Mail Merge > Labels > Update Labels > Finish & Merge.",
        "1|Theo dõi thay đổi|Bật Track Changes;Sửa 3 câu và xóa 1 đoạn;Thêm 2 comment góp ý;Chấp nhận một thay đổi, từ chối một thay đổi|Review > Track Changes; New Comment; Accept / Reject.",
        "1|Bảo vệ văn bản|Chỉ cho phép điền form, không sửa nội dung;Đặt mật khẩu bảo vệ;Thử sửa nội dung bị chặn|Review > Restrict Editing > Filling in forms > Yes, Start Enforcing Protection.",
        "1|Form nhập liệu|Chèn Content Control dạng Text cho Họ tên;Dropdown chọn Lớp có 3 lựa chọn;Date Picker cho Ngày sinh|Developer > Controls (Plain Text, Drop-Down List, Date Picker) > Properties.",
        "2|Tạo bảng điểm|Tạo bảng 5 cột 8 dòng;Dòng tiêu đề in đậm, nền xanh nhạt;Căn giữa nội dung các cột số|Insert > Table; Table Design > Shading; Layout > Align Center.",
        "2|Gộp và tách ô|Gộp 3 ô tiêu đề nhóm \"Điểm thành phần\";Tách 1 ô thành 2 cột;Tiêu đề nhóm căn giữa|Layout > Merge Cells; Layout > Split Cells.",
        "2|Tính toán trong bảng|Cột Tổng dùng công thức =SUM(LEFT);Dòng cuối tính trung bình =AVERAGE(ABOVE);Định dạng số 1 chữ số thập phân|Layout > Formula (Number format 0.0); F9 để cập nhật.",
        "2|Sắp xếp bảng|Sắp xếp bảng theo cột Điểm giảm dần;Cùng điểm thì theo Họ tên tăng dần;Dòng tiêu đề không bị sắp xếp|Layout > Sort (My list has Header row; Then by).",
        "2|Lặp dòng tiêu đề bảng|Bảng dài hơn một trang;Dòng tiêu đề tự lặp lại ở trang sau;Không cho dòng bị cắt ngang trang|Layout > Repeat Header Rows; Table Properties > Row > bỏ Allow row to break across pages.",
        "2|Chuyển văn bản thành bảng|Dữ liệu cách nhau bằng dấu phẩy;Chuyển thành bảng 4 cột;Áp dụng Table Style có sẵn|Insert > Table > Convert Text to Table (Separate text at Commas); Table Design > Styles.",
        "2|Kẻ viền bảng tùy chỉnh|Viền ngoài nét đôi 1.5 pt;Viền trong nét đơn 0.5 pt;Bỏ viền dọc bên trong|Table Design > Borders > Borders and Shading (Custom).",
        "2|Bảng biểu mẫu đơn xin phép|Tạo bảng 2 cột làm khung đơn;Ẩn viền bảng;Các dòng có độ cao cố định 0.8 cm|Table Properties > Row (Specify height, Exactly); Borders > No Border.",
        "2|Chèn biểu đồ vào Word|Chèn biểu đồ cột từ dữ liệu bảng điểm;Có tiêu đề và chú thích;Biểu đồ đặt sau bảng, căn giữa|Insert > Chart > Column; nhập dữ liệu vào sheet; Chart Elements.",
        "2|SmartArt quy trình|Chèn SmartArt Process 5 bước;Đổi màu Colorful;Gõ nội dung từng bước|Insert > SmartArt > Process; SmartArt Design > Change Colors.",
        "2|Textbox và Shape|Chèn Textbox ghi chú bên lề;Chèn mũi tên nối tới đoạn liên quan;Nhóm Textbox và mũi tên|Insert > Text Box; Insert > Shapes; chọn cả hai > Group.",
        "2|Bố cục trang hướng dọc và ngang|Trang 1-2 hướng dọc;Trang 3 chứa bảng lớn hướng ngang;Trang 4 trở lại hướng dọc|Section Break Next Page trước và sau trang 3; Orientation cho từng section.",
        "2|Phương trình toán học|Chèn phương trình bậc hai và công thức nghiệm;Dùng phân số và căn bậc hai;Căn giữa phương trình|Insert > Equation (Fraction, Radical).",
        "2|In ấn và xuất PDF|Xem trước bản in;Xuất văn bản ra PDF;PDF giữ liên kết mục lục|File > Print; File > Export > Create PDF (Options: Create bookmarks using Headings).",
        "2|Hoàn thiện báo cáo tổng hợp|Bìa, mục lục, 3 chương có Heading;Header/footer và số trang;Danh mục hình và tài liệu tham khảo|Kết hợp Cover Page, Table of Contents, Section Break, Captions và Bibliography."
    ];

    private static readonly string[] Excel =
    [
        "0|Tính tổng và trung bình|Cột Tổng dùng SUM;Cột Trung bình dùng AVERAGE;Làm tròn 2 chữ số bằng ROUND|=SUM(C2:E2); =ROUND(AVERAGE(C2:E2),2).",
        "0|Địa chỉ tuyệt đối|Tính thành tiền = Số lượng x Đơn giá;Tính thuế VAT theo ô tỷ lệ cố định;Sao chép công thức cho cả cột đúng kết quả|=C2*D2; =E2*$H$1 (F4 để khóa ô).",
        "0|Tìm giá trị lớn nhất, nhỏ nhất|Tìm điểm cao nhất bằng MAX;Tìm điểm thấp nhất bằng MIN;Đếm số học viên bằng COUNTA|=MAX(F2:F31); =MIN(F2:F31); =COUNTA(B2:B31).",
        "0|Hàm IF xếp loại|Xếp loại Đạt nếu điểm ≥ 5, ngược lại Không đạt;Dùng IF lồng để xếp Giỏi/Khá/TB/Yếu;Kết quả đúng cho mọi dòng|=IF(F2>=8,\"Giỏi\",IF(F2>=6.5,\"Khá\",IF(F2>=5,\"TB\",\"Yếu\"))).",
        "0|Hàm AND, OR|Học bổng khi điểm TB ≥ 8 VÀ không môn nào dưới 6;Ưu tiên khi là con thương binh HOẶC vùng sâu;Kết quả hiển thị Có/Không|=IF(AND(F2>=8,MIN(C2:E2)>=6),\"Có\",\"Không\"); =IF(OR(G2=\"TB\",H2=\"VS\"),\"Có\",\"Không\").",
        "0|Đếm và tổng có điều kiện|Đếm số học viên Đạt bằng COUNTIF;Tổng doanh thu theo khu vực bằng SUMIF;Trung bình theo lớp bằng AVERAGEIF|=COUNTIF(G2:G31,\"Đạt\"); =SUMIF(B:B,\"Bắc\",E:E); =AVERAGEIF(C:C,\"K02\",F:F).",
        "0|Nhiều điều kiện|Đếm nữ đạt loại Giỏi bằng COUNTIFS;Tổng doanh thu tháng 1 khu vực Nam bằng SUMIFS;Kết quả đặt trong bảng thống kê riêng|=COUNTIFS(D:D,\"Nữ\",H:H,\"Giỏi\"); =SUMIFS(E:E,B:B,\"Nam\",C:C,1).",
        "0|Hàm xử lý chuỗi|Tách Họ bằng LEFT và FIND;Tách Tên bằng RIGHT và LEN;Ghép mã = 3 ký tự đầu lớp & số thứ tự bằng CONCAT|=LEFT(B2,FIND(\" \",B2)-1); =RIGHT(B2,LEN(B2)-FIND(\"@\",SUBSTITUTE(B2,\" \",\"@\",LEN(B2)-LEN(SUBSTITUTE(B2,\" \",\"\"))))).",
        "0|Chuẩn hóa dữ liệu chữ|Xóa khoảng trắng thừa bằng TRIM;Viết hoa chữ cái đầu bằng PROPER;Chuyển mã về chữ hoa bằng UPPER|=PROPER(TRIM(B2)); =UPPER(C2).",
        "0|Hàm ngày tháng|Tính tuổi từ ngày sinh bằng YEAR và TODAY;Tính số ngày giữa hai ngày;Lấy thứ trong tuần bằng TEXT|=YEAR(TODAY())-YEAR(C2); =D2-C2; =TEXT(C2,\"dddd\").",
        "0|Tính số ngày làm việc|Số ngày làm việc giữa hai ngày bằng NETWORKDAYS;Trừ các ngày lễ trong danh sách;Ngày hoàn thành sau 10 ngày làm việc bằng WORKDAY|=NETWORKDAYS(B2,C2,$H$2:$H$6); =WORKDAY(B2,10,$H$2:$H$6).",
        "0|Định dạng số và tiền tệ|Cột Thành tiền định dạng #,##0 \"đ\";Cột Tỷ lệ dạng phần trăm 1 chữ số;Ngày dạng dd/mm/yyyy|Ctrl+1 > Number > Custom: #,##0 \"đ\"; Percentage; Custom dd/mm/yyyy.",
        "0|Định dạng có điều kiện|Tô đỏ các điểm dưới 5;Data Bar cho cột Tổng;Icon Set 3 mũi tên cho cột Xếp hạng|Home > Conditional Formatting > Highlight Cells Rules / Data Bars / Icon Sets.",
        "0|Định dạng có điều kiện bằng công thức|Tô nền vàng cả dòng nếu Kết quả = \"Không đạt\";Công thức dùng địa chỉ hỗn hợp;Áp dụng cho toàn bảng|Conditional Formatting > New Rule > Use a formula: =$G2=\"Không đạt\".",
        "0|Xếp hạng|Xếp hạng điểm bằng RANK.EQ;Hạng 1 là điểm cao nhất;Cùng điểm cùng hạng|=RANK.EQ(F2,$F$2:$F$31,0).",
        "0|Kiểm tra dữ liệu nhập (Data Validation)|Cột Điểm chỉ nhận số từ 0 đến 10;Cột Giới tính chọn từ danh sách Nam/Nữ;Thông báo lỗi bằng tiếng Việt|Data > Data Validation (Decimal between 0 and 10; List: Nam,Nữ; Error Alert).",
        "0|Xử lý lỗi công thức|Bọc công thức chia bằng IFERROR;Hiển thị \"—\" khi lỗi;Không còn ô #DIV/0! nào|=IFERROR(E2/D2,\"—\").",
        "1|Tra cứu VLOOKUP|Lấy tên hàng từ bảng danh mục bằng VLOOKUP;Tra cứu chính xác (FALSE);Sao chép đúng cho cả cột|=VLOOKUP(B2,$J$2:$L$10,2,FALSE).",
        "1|VLOOKUP tra cứu gần đúng|Xếp loại theo bảng mốc điểm bằng VLOOKUP TRUE;Bảng mốc sắp xếp tăng dần;Kết quả đúng mọi dòng|=VLOOKUP(F2,$J$2:$K$6,2,TRUE).",
        "1|Tra cứu HLOOKUP|Lấy phụ cấp theo chức vụ từ bảng ngang bằng HLOOKUP;Tra cứu chính xác;Tính lương = lương cơ bản + phụ cấp|=HLOOKUP(C2,$J$1:$N$2,2,FALSE).",
        "1|INDEX và MATCH|Tra cứu đơn giá theo mã bằng INDEX/MATCH;Tra cứu theo cột bên trái mã;Không dùng VLOOKUP|=INDEX($J$2:$J$20,MATCH(B2,$K$2:$K$20,0)).",
        "1|Tra cứu hai chiều|Tra giá theo Mã hàng (dòng) và Tháng (cột);Dùng INDEX với hai MATCH;Đổi tháng thì kết quả tự đổi|=INDEX($B$2:$M$20,MATCH(P2,$A$2:$A$20,0),MATCH(Q2,$B$1:$M$1,0)).",
        "1|XLOOKUP|Tra tên học viên theo mã bằng XLOOKUP;Hiển thị \"Không có\" khi không tìm thấy;Trả về đồng thời 2 cột Họ tên và Lớp|=XLOOKUP(B2,$J:$J,$K:$L,\"Không có\").",
        "1|Mã hóa ký tự để tra cứu|Lấy 2 ký tự đầu mã làm mã khu vực;Tra tên khu vực từ bảng phụ;Lấy ký tự cuối xác định loại hàng|=VLOOKUP(LEFT(B2,2),$J$2:$K$8,2,FALSE); =RIGHT(B2,1).",
        "1|Kết hợp IF và VLOOKUP|Đơn giá phụ thuộc loại hàng tra từ bảng;Loại 1 lấy giá sỉ, loại 2 lấy giá lẻ;Tính thành tiền|=IF(C2=1,VLOOKUP(B2,$J:$L,2,0),VLOOKUP(B2,$J:$L,3,0))*D2.",
        "1|Danh sách thả xuống phụ thuộc|Danh sách Tỉnh;Danh sách Huyện thay đổi theo Tỉnh đã chọn;Dùng Name và INDIRECT|Formulas > Create from Selection; Data Validation List: =INDIRECT(A2).",
        "1|Lọc dữ liệu AutoFilter|Lọc học viên lớp K02;Lọc điểm từ 7 đến 9;Lọc tên bắt đầu bằng chữ N|Data > Filter; Number Filters > Between; Text Filters > Begins With.",
        "1|Lọc nâng cao (Advanced Filter)|Tạo vùng điều kiện 2 dòng (OR);Lọc ra vùng khác trên cùng sheet;Chỉ lấy các cột Họ tên, Lớp, Điểm|Data > Advanced (Copy to another location, Criteria range).",
        "1|Sắp xếp nhiều cấp|Sắp xếp theo Lớp tăng dần;Cùng lớp theo Điểm giảm dần;Cùng điểm theo Tên A-Z|Data > Sort > Add Level.",
        "1|Hàm FILTER và SORT|Dùng FILTER lấy học viên đạt;Dùng SORT sắp kết quả theo điểm giảm;Kết quả tự cập nhật khi dữ liệu đổi|=SORT(FILTER(A2:F31,G2:G31=\"Đạt\"),6,-1).",
        "1|Loại bỏ trùng lặp|Xóa các dòng trùng mã học viên;Dùng UNIQUE liệt kê danh sách lớp;Đếm số lớp khác nhau|Data > Remove Duplicates; =UNIQUE(C2:C100); =COUNTA(UNIQUE(C2:C100)).",
        "1|Tổng hợp nhiều sheet|3 sheet Tháng 1, 2, 3 cùng cấu trúc;Sheet Quý tính tổng 3D;Sửa số liệu tháng thì quý tự cập nhật|=SUM('Tháng 1:Tháng 3'!C2).",
        "1|Consolidate|Gộp dữ liệu 3 chi nhánh bằng Consolidate;Hàm Sum theo nhãn dòng và cột;Liên kết tới dữ liệu nguồn|Data > Consolidate (Function Sum, Top row, Left column, Create links).",
        "1|Subtotal|Sắp xếp theo khu vực;Tạo Subtotal tổng doanh thu theo khu vực;Thu gọn về mức 2|Data > Subtotal (At each change in Khu vực, Sum Doanh thu).",
        "2|Biểu đồ cột|Vẽ biểu đồ cột điểm trung bình các lớp;Có tiêu đề và nhãn trục;Hiển thị nhãn dữ liệu|Insert > Column Chart; Chart Elements > Axis Titles, Data Labels.",
        "2|Biểu đồ tròn|Vẽ biểu đồ tròn tỷ lệ xếp loại;Hiển thị phần trăm;Tách miếng Giỏi ra khỏi tâm|Insert > Pie; Data Labels > Percentage; kéo miếng ra (Point Explosion).",
        "2|Biểu đồ đường|Vẽ biểu đồ doanh thu 12 tháng;Thêm đường xu hướng tuyến tính;Đặt marker cho mỗi điểm|Insert > Line with Markers; Chart Elements > Trendline > Linear.",
        "2|Biểu đồ kết hợp|Cột doanh thu và đường lợi nhuận;Lợi nhuận dùng trục phụ;Chú thích đặt dưới biểu đồ|Insert > Combo Chart (Secondary Axis); Legend > Bottom.",
        "2|Sparkline|Tạo Sparkline đường cho từng dòng doanh thu;Đánh dấu điểm cao nhất;Màu sparkline xanh|Insert > Sparklines > Line; Sparkline > High Point.",
        "2|Pivot Table cơ bản|Tạo PivotTable doanh thu theo khu vực;Cột theo quý;Định dạng số có phân cách hàng nghìn|Insert > PivotTable; Rows: Khu vực, Columns: Quý, Values: Sum of Doanh thu; Number Format.",
        "2|Pivot Table nhóm dữ liệu|Nhóm ngày theo Tháng và Quý;Hiển thị % so với tổng;Lọc theo nhân viên bằng Slicer|Group > Months, Quarters; Show Values As > % of Grand Total; Insert Slicer.",
        "2|Pivot Chart|Tạo PivotChart từ PivotTable;Biểu đồ cột chồng;Lọc trực tiếp trên biểu đồ|PivotTable Analyze > PivotChart > Stacked Column.",
        "2|Calculated Field|Thêm trường Lợi nhuận = Doanh thu - Chi phí trong Pivot;Hiển thị tổng lợi nhuận theo khu vực;Định dạng số|PivotTable Analyze > Fields, Items & Sets > Calculated Field.",
        "2|Goal Seek|Tính số lượng cần bán để lợi nhuận đạt 100 triệu;Dùng Goal Seek;Ghi kết quả vào ô ghi chú|Data > What-If Analysis > Goal Seek (Set cell, To value, By changing cell).",
        "2|Bảng dữ liệu (Data Table)|Bảng tính tiền trả góp theo lãi suất và kỳ hạn;Dùng hàm PMT;Data Table hai biến|=PMT(B2/12,B3,-B1); What-If Analysis > Data Table (Row/Column input cell).",
        "2|Định dạng bảng (Format as Table)|Chuyển vùng dữ liệu thành Table;Bật Total Row;Dùng tham chiếu có cấu trúc trong công thức|Home > Format as Table; Table Design > Total Row; =[@SoLuong]*[@DonGia].",
        "2|Cố định dòng cột và in ấn|Freeze dòng tiêu đề và cột Họ tên;In vừa 1 trang ngang;Lặp dòng tiêu đề khi in|View > Freeze Panes; Page Layout > Fit to 1 page wide; Print Titles.",
        "2|Bảo vệ trang tính|Khóa các ô công thức;Cho phép nhập ở cột điểm;Đặt mật khẩu bảo vệ sheet|Format Cells > Protection (bỏ Locked ở ô nhập); Review > Protect Sheet.",
        "2|Dashboard mini|Bảng KPI tổng doanh thu, số đơn, trung bình;Một biểu đồ và một slicer;Bố trí gọn trên một sheet|Kết hợp SUM/COUNT/AVERAGE, PivotChart và Slicer trên sheet Dashboard.",
        "2|Bài tổng hợp quản lý bán hàng|Tra cứu tên hàng và đơn giá;Tính thành tiền, giảm giá theo điều kiện;Thống kê theo loại và vẽ biểu đồ|Kết hợp VLOOKUP, IF, SUMIF và biểu đồ cột."
    ];

    private static readonly string[] PowerPoint =
    [
        "0|Bài trình bày 5 slide đầu tiên|Slide tiêu đề có tên đề tài và tác giả;4 slide nội dung dạng Title and Content;Áp dụng một Theme thống nhất|Home > New Slide > Layout; Design > Themes.",
        "0|Chỉnh Slide Master|Đổi font tiêu đề trên Slide Master;Chèn logo góc phải mọi slide;Mọi slide tự cập nhật|View > Slide Master; chỉnh slide master gốc (trên cùng); Insert > Pictures.",
        "0|Tạo Layout riêng|Tạo layout \"Hai ảnh\" trong Slide Master;Có 2 Picture Placeholder và tiêu đề;Dùng layout đó cho 2 slide|Slide Master > Insert Layout > Insert Placeholder > Picture.",
        "0|Footer và số slide|Hiển thị số slide ở mọi slide trừ slide tiêu đề;Footer ghi tên đơn vị;Ngày cập nhật tự động|Insert > Header & Footer (Slide number, Footer, Date and time: Update automatically, Don't show on title slide).",
        "0|Màu chủ đề tùy chỉnh|Tạo bộ màu theme riêng;Màu Accent 1 là xanh Office;Áp dụng cho toàn bài|Design > Variants > Colors > Customize Colors.",
        "0|Font chủ đề tùy chỉnh|Tạo bộ font theme: tiêu đề Oswald, nội dung Roboto;Áp dụng cho toàn bài;Không còn font lạ trên slide|Design > Variants > Fonts > Customize Fonts.",
        "0|Nền slide|Đặt ảnh nền cho slide tiêu đề;Các slide còn lại nền gradient 2 màu;Chữ vẫn dễ đọc|Design > Format Background (Picture fill / Gradient fill).",
        "0|Sắp xếp bố cục với Guides|Bật Guides và Gridlines;Căn 4 hình đều nhau theo hàng ngang;Khoảng cách giữa các hình bằng nhau|View > Guides; Shape Format > Align > Distribute Horizontally.",
        "0|SmartArt sơ đồ tổ chức|Chèn sơ đồ tổ chức 3 cấp;Đổi kiểu SmartArt Style;Thêm 2 nhân viên cấp dưới|Insert > SmartArt > Hierarchy; SmartArt Design > Add Shape.",
        "0|Chuyển danh sách thành SmartArt|Slide có danh sách 5 ý;Chuyển thành SmartArt dạng Basic Block List;Đổi màu Colorful|Chọn khung chữ > Home > Convert to SmartArt.",
        "0|Chèn bảng vào slide|Bảng 4 cột 5 dòng so sánh sản phẩm;Áp dụng Table Style;Dòng tiêu đề nổi bật|Insert > Table; Table Design > Table Styles.",
        "0|Chèn biểu đồ vào slide|Biểu đồ cột doanh thu 4 quý;Có tiêu đề và nhãn dữ liệu;Màu theo theme|Insert > Chart > Column; Chart Elements.",
        "0|Hình ảnh và cắt ảnh|Chèn 3 ảnh minh họa;Crop ảnh thành hình tròn;Thêm viền và đổ bóng|Picture Format > Crop > Crop to Shape > Oval; Picture Styles.",
        "0|Xóa nền ảnh|Chèn ảnh sản phẩm;Dùng Remove Background tách nền;Đặt ảnh lên nền slide màu|Picture Format > Remove Background > Keep Changes.",
        "0|Shape và nhóm đối tượng|Vẽ sơ đồ 4 khối nối bằng mũi tên;Nhóm toàn bộ sơ đồ;Đổi màu đồng loạt|Insert > Shapes; chọn tất cả > Group; Shape Fill.",
        "0|Merge Shapes|Tạo biểu tượng bằng Merge Shapes (Union/Subtract);Tô màu theme;Dùng làm icon trên 2 slide|Chọn các hình > Shape Format > Merge Shapes.",
        "0|Chèn icon và 3D model|Chèn 4 icon minh họa;Đổi màu icon theo theme;Chèn một 3D model xoay góc nghiêng|Insert > Icons; Graphics Format > Graphics Fill; Insert > 3D Models.",
        "0|Chèn video|Chèn video minh họa vào slide;Cắt video còn 20 giây;Tự phát khi chuyển tới slide|Insert > Video; Playback > Trim Video; Start: Automatically.",
        "0|Chèn âm thanh nền|Chèn nhạc nền từ slide 1;Phát xuyên suốt các slide;Ẩn biểu tượng loa khi trình chiếu|Insert > Audio; Playback > Play in Background.",
        "0|Siêu liên kết|Slide mục lục có liên kết tới từng phần;Mỗi phần có nút quay lại mục lục;Một liên kết tới trang web|Insert > Link > Place in This Document; Insert > Shapes > Action Buttons.",
        "0|Section trong bài trình bày|Chia bài thành 3 Section;Đặt tên Section rõ ràng;Thu gọn để sắp xếp lại thứ tự phần|Home > Section > Add Section / Rename Section.",
        "0|Ghi chú người thuyết trình|Thêm Speaker Notes cho 5 slide;In bản Notes Pages;Ghi chú ngắn gọn từng ý|View > Notes; File > Print > Notes Pages.",
        "0|Chuyển Word outline thành slide|Soạn dàn ý trong Word bằng Heading;Nhập vào PowerPoint bằng Slides from Outline;Kiểm tra mỗi Heading 1 thành một slide|Home > New Slide > Slides from Outline.",
        "0|Photo Album|Tạo Photo Album 8 ảnh;Mỗi slide 2 ảnh có caption;Khung ảnh bo góc|Insert > Photo Album > New Photo Album (Picture layout 2 pictures with title, Frame shape).",
        "0|Thiết kế slide kết thúc|Slide cảm ơn có thông tin liên hệ;Dùng icon cho email, điện thoại;Bố cục cân đối với slide tiêu đề|Insert > Icons; căn bằng Align.",
        "0|Designer gợi ý bố cục|Dùng Designer cho 3 slide có ảnh;Chọn bố cục phù hợp nội dung;Giữ thống nhất theme|Design > Designer (Design Ideas).",
        "0|Zoom tóm tắt|Tạo Summary Zoom cho các Section;Bấm vào từng mục để nhảy tới phần đó;Quay lại slide Zoom sau mỗi phần|Insert > Zoom > Summary Zoom (Return to Zoom).",
        "1|Hiệu ứng chuyển slide|Áp dụng hiệu ứng Fade cho mọi slide;Thời lượng 0.8 giây;Slide tiêu đề dùng hiệu ứng Morph|Transitions > Fade > Duration 0.8 > Apply To All.",
        "1|Hiệu ứng Morph|Nhân đôi slide;Di chuyển và phóng to đối tượng ở slide sau;Áp dụng Morph để chuyển động mượt|Duplicate Slide; Transitions > Morph.",
        "1|Hiệu ứng xuất hiện theo từng ý|Danh sách 5 ý xuất hiện lần lượt;Hiệu ứng Fly In từ trái;Mỗi ý xuất hiện khi bấm chuột|Animations > Fly In > Effect Options > From Left, By Paragraph.",
        "1|Hiệu ứng nhấn mạnh|Con số quan trọng có hiệu ứng Pulse;Lặp lại 2 lần;Bắt đầu After Previous|Animations > Emphasis > Pulse; Timing > Repeat 2, Start After Previous.",
        "1|Hiệu ứng thoát|Hình minh họa biến mất bằng Fade Out;Sau đó hình mới xuất hiện;Hai hiệu ứng nối tiếp tự động|Animations > Exit > Fade; Start: After Previous.",
        "1|Đường chuyển động|Vẽ đường chuyển động cho một hình theo đường cong;Kết thúc ở góc phải;Thời lượng 2 giây|Animations > Motion Paths > Custom Path; Duration 2.",
        "1|Animation Painter|Tạo hiệu ứng cho một khối;Dùng Animation Painter sao chép cho 3 khối khác;Thứ tự xuất hiện đúng|Animations > Animation Painter.",
        "1|Animation Pane và thời gian|Sắp xếp thứ tự hiệu ứng trong Animation Pane;Đặt delay 0.5 giây giữa các hiệu ứng;Chạy thử đúng thứ tự|Animations > Animation Pane; Timing > Delay.",
        "1|Trigger|Bấm vào câu hỏi thì đáp án hiện ra;Dùng Trigger On Click of;Áp dụng cho 3 câu hỏi|Animations > Trigger > On Click of.",
        "1|Câu đố trắc nghiệm trên slide|Slide câu hỏi 4 đáp án;Bấm đáp án đúng hiện \"Chính xác\";Bấm đáp án sai hiện \"Thử lại\"|Kết hợp Shapes và Trigger cho từng đáp án.",
        "1|Biểu đồ có hiệu ứng|Biểu đồ cột xuất hiện theo từng chuỗi;Hiệu ứng Wipe từ dưới lên;Bắt đầu sau khi bấm chuột|Chọn biểu đồ > Animations > Wipe > Effect Options > By Series.",
        "1|SmartArt có hiệu ứng|SmartArt quy trình xuất hiện từng bước;Hiệu ứng Zoom;Mỗi bước tự động sau 1 giây|Animations > Zoom > Effect Options > One by One; After Previous, Delay 1.",
        "1|Đếm ngược bằng hiệu ứng|Tạo 5 số 5-4-3-2-1 chồng nhau;Mỗi số xuất hiện rồi biến mất sau 1 giây;Chạy tự động|Appear + Disappear, After Previous, Delay 1 cho từng số.",
        "1|Tự động chuyển slide|Mỗi slide tự chuyển sau 5 giây;Không cần bấm chuột;Trình chiếu lặp lại liên tục|Transitions > After 00:05; Slide Show > Set Up Slide Show > Loop continuously.",
        "1|Ghi thời gian trình chiếu|Dùng Rehearse Timings cho toàn bài;Lưu thời gian từng slide;Trình chiếu theo thời gian đã ghi|Slide Show > Rehearse Timings > Yes.",
        "1|Trình chiếu tùy chỉnh|Tạo Custom Show chỉ gồm 5 slide chính;Đặt tên \"Bản ngắn\";Trình chiếu bản ngắn|Slide Show > Custom Slide Show > New.",
        "1|Ẩn slide|Ẩn 2 slide phụ lục;Trình chiếu không hiện slide ẩn;Liên kết tới slide ẩn khi cần|Chuột phải slide > Hide Slide; Insert > Link > Place in This Document.",
        "1|Ghi hình bài trình bày|Ghi lời thuyết minh cho 3 slide;Xuất ra video MP4;Video có âm thanh và hiệu ứng|Slide Show > Record; File > Export > Create a Video.",
        "1|Xuất PDF và Handout|Xuất bài ra PDF;In Handout 3 slide/trang có dòng ghi chú;Tên file đúng quy định|File > Export > PDF; File > Print > Handouts 3 Slides.",
        "1|Lưu dạng trình chiếu|Lưu file dạng PowerPoint Show .ppsx;Mở file chạy thẳng chế độ trình chiếu;Giữ nguyên hiệu ứng|File > Save As > PowerPoint Show (*.ppsx).",
        "1|Nhúng font và nén ảnh|Nhúng font vào file;Nén ảnh xuống 150 ppi;Dung lượng file giảm|File > Options > Save > Embed fonts; Picture Format > Compress Pictures.",
        "1|Kiểm tra trợ năng|Thêm Alt Text cho mọi ảnh;Chạy Check Accessibility;Sửa hết lỗi được báo|Review > Check Accessibility; chuột phải ảnh > View Alt Text.",
        "1|Bài thuyết trình tổng hợp|8-10 slide có Slide Master, SmartArt, biểu đồ;Hiệu ứng chuyển slide và hiệu ứng đối tượng hợp lý;Có mục lục liên kết và slide kết thúc|Kết hợp Slide Master, SmartArt, Chart, Transitions, Animations và Links."
    ];

    public static async Task SeedAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IConfiguration config,
        ILogger logger)
    {
        if (await db.PracticalExercises.AnyAsync(e => e.Title.StartsWith("W01. "))) return;

        var admin = await userManager.FindByNameAsync(config["Seed:Admin:UserName"] ?? "admin");
        if (admin is null) return;

        var modules = await db.Modules.Include(m => m.Topics).ToListAsync();
        var word = FindTopics(modules, "Word");
        var excel = FindTopics(modules, "Spreadsheet", "Excel");
        var ppt = FindTopics(modules, "Presentation", "PowerPoint");
        if (word.Count == 0 || excel.Count == 0 || ppt.Count == 0)
        {
            logger.LogWarning("Practical bank seed skipped: Word / Excel / PowerPoint modules not found.");
            return;
        }

        var all = new List<PracticalExercise>();
        all.AddRange(Build(Word, "W", OfficeApp.Word, word, admin.Id));
        all.AddRange(Build(Excel, "E", OfficeApp.Excel, excel, admin.Id));
        all.AddRange(Build(PowerPoint, "P", OfficeApp.PowerPoint, ppt, admin.Id));
        db.PracticalExercises.AddRange(all);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} practical bank exercises.", all.Count);

        await SeedDemoSetsAsync(db, userManager, all);
    }

    private const string StarterFolder = "/uploads/starters/bank/";

    /// <summary>File checks of bank exercises: code, criterion number, rule, parameter.</summary>
    private static readonly (string Code, int Item, string Rule, string? Param)[] FileChecks =
    [
        ("W01", 1, "WordFont", "Times New Roman; 13"), ("W01", 2, "WordAlign", "đều"), ("W01", 3, "WordLineSpacing", "1.5"),
        ("W03", 1, "WordColumns", "2"), ("W13", 3, "WordLandscape", null),
        ("W14", 1, "WordMargins", "trên=2; dưới=2"), ("W14", 2, "WordMargins", "trái=3; phải=1.5"),
        ("W20", 1, "WordHeadings", "4"), ("W20", 2, "WordToc", null), ("W25", 1, "WordFootnotes", "3"),
        ("P04", 1, "PptSlideNumber", "4"), ("P11", 1, "PptTables", "1"), ("P12", 1, "PptCharts", "1"),
        ("P21", 1, "PptSections", "3"), ("P22", 1, "PptNotes", "5"), ("P28", 1, "PptTransitions", null)
    ];

    /// <summary>
    /// Starter files, time limits and file checks of the 150 bank exercises, for new databases and for those seeded before
    /// these existed. The files are embedded in the application and written to App_Data again when they are missing there
    /// (for example after the database was restored on another computer).
    /// </summary>
    public static async Task SeedStartersAsync(ApplicationDbContext db, string privateRoot, ILogger logger)
    {
        var assembly = typeof(PracticalBankSeeder).Assembly;
        const string prefix = "PracticalStarter/";
        var files = assembly.GetManifestResourceNames().Where(n => n.StartsWith(prefix, StringComparison.Ordinal))
            .ToDictionary(n => Path.GetFileNameWithoutExtension(n[prefix.Length..]), n => n[prefix.Length..]);
        var titles = new[] { (Word, "W"), (Excel, "E"), (PowerPoint, "P") }
            .SelectMany(x => x.Item1.Select((line, i) => (Code: $"{x.Item2}{i + 1:00}", Line: line)))
            .ToDictionary(x => $"{x.Code}. {x.Line.Split('|')[1]}", x => x.Code);

        // An exercise renamed or given another file by an instructor is left alone.
        var pending = (await db.PracticalExercises.Include(e => e.Checklists).Where(e => e.StarterFilePath == null).ToListAsync())
            .Where(e => titles.ContainsKey(e.Title)).ToList();
        foreach (var e in pending)
        {
            var code = titles[e.Title];
            var file = files[code];
            e.StarterFilePath = StarterFolder + file;
            e.StarterFileName = $"{code}_de-bai{Path.GetExtension(file)}";
            e.TimeLimitMinutes ??= e.Checklists.Count >= 4 ? 30 : 20;
            foreach (var check in FileChecks.Where(c => c.Code == code))
            {
                if (e.Checklists.FirstOrDefault(c => c.OrderIndex == check.Item) is not { CheckRule: null, CheckCell: null } item) continue;
                item.CheckRule = check.Rule;
                item.ExpectedValue = check.Param;
            }
        }
        if (pending.Count > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Added starter files and time limits to {Count} bank exercises.", pending.Count);
        }

        var used = await db.PracticalExercises.Where(e => e.StarterFilePath != null && e.StarterFilePath.StartsWith(StarterFolder))
            .Select(e => e.StarterFilePath!).ToListAsync();
        foreach (var path in used)
        {
            var target = Helpers.FileUploadHelper.ResolvePath(path, privateRoot);
            if (target is null || File.Exists(target)) continue;
            await using var source = assembly.GetManifestResourceStream(prefix + Path.GetFileName(path));
            if (source is null) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            await using var output = File.Create(target);
            await source.CopyToAsync(output);
        }
    }

    private static List<Topic> FindTopics(List<Module> modules, params string[] keys) =>
        modules.FirstOrDefault(m => keys.Any(k => m.Name.Contains(k, StringComparison.OrdinalIgnoreCase)))?
            .Topics.OrderBy(t => t.DisplayOrder).ToList() ?? [];

    private static IEnumerable<PracticalExercise> Build(string[] lines, string prefix, OfficeApp app, List<Topic> topics, string creatorId)
    {
        var n = 1;
        foreach (var line in lines)
        {
            var parts = line.Split('|');
            var topic = topics[Math.Min(int.Parse(parts[0]), topics.Count - 1)];
            var steps = parts[2].Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var points = Distribute(steps.Length);
            var exercise = new PracticalExercise
            {
                Title = $"{prefix}{n:00}. {parts[1]}",
                Description = $"Mở {app.ToString()} và thực hiện các yêu cầu sau, lưu bài với tên HoTen_{prefix}{n:00}:\n"
                              + string.Join("\n", steps.Select((s, i) => $"{i + 1}. {s}.")),
                TopicId = topic.TopicId,
                OfficeApp = app,
                MaxScore = 10,
                SolutionNote = "Gợi ý: " + parts[3],
                CreatedById = creatorId,
                CreatedAt = DateTime.UtcNow,
                Checklists = steps.Select((s, i) => new GradingChecklist { Criterion = s, Points = points[i], OrderIndex = i + 1 }).ToList()
            };
            n++;
            yield return exercise;
        }
    }

    /// <summary>Splits 10 points into <paramref name="count"/> parts in 0.5 steps (the first parts take the remainder).</summary>
    private static decimal[] Distribute(int count)
    {
        var halves = 20; // 10 points in half-point units
        var result = new decimal[count];
        for (var i = 0; i < count; i++)
        {
            var share = halves / (count - i);
            result[i] = share / 2m;
            halves -= share;
        }
        Array.Reverse(result);
        return result;
    }

    private static async Task SeedDemoSetsAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager,
        List<PracticalExercise> bank)
    {
        if (await db.PracticeSets.AnyAsync()) return;
        var instructor = await userManager.FindByNameAsync("instructor1");
        var running = await db.Classes.FirstOrDefaultAsync(c => c.Code == "THVP-K02");
        var finished = await db.Classes.FirstOrDefaultAsync(c => c.Code == "THVP-K01");
        if (instructor is null || running is null) return;

        PracticeSet NewSet(string title, string description, IEnumerable<PracticalExercise> items) => new()
        {
            Title = title,
            Description = description,
            CreatedById = instructor.Id,
            Items = items.Select((e, i) => new PracticeSetItem { PracticalExerciseId = e.Id, DisplayOrder = i + 1 }).ToList()
        };

        var week1 = NewSet("Luyện tập tuần 1 - Văn bản và bảng tính cơ bản", "Ôn định dạng văn bản Word và công thức Excel cơ bản.",
            bank.Where(e => e.Title is "W01. Định dạng đoạn văn giới thiệu" or "W36. Tạo bảng điểm"
                                      || e.Title.StartsWith("E01.") || e.Title.StartsWith("E04.") || e.Title.StartsWith("P01.")));
        var review = NewSet("Ôn tập khoá 01", "Bộ bài ôn tập cho khoá đã kết thúc.",
            bank.Where(e => e.Title.StartsWith("W20.") || e.Title.StartsWith("E18.") || e.Title.StartsWith("P28.")));
        db.PracticeSets.AddRange(week1, review);
        await db.SaveChangesAsync();

        var today = DateTime.Today;
        db.PracticeAssignments.Add(new PracticeAssignment
        {
            PracticeSetId = week1.Id, ClassId = running.ClassId, OpenAt = today.AddDays(-1), DueAt = today.AddDays(14).AddHours(23),
            SolutionMode = SolutionOpenMode.AfterGraded, AssignedById = instructor.Id
        });
        if (finished is not null)
        {
            db.PracticeAssignments.Add(new PracticeAssignment
            {
                PracticeSetId = review.Id, ClassId = finished.ClassId, OpenAt = finished.StartDate, DueAt = finished.EndDate,
                SolutionMode = SolutionOpenMode.AfterDue, AssignedById = instructor.Id
            });
        }
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Demo of the online spreadsheet and the ClosedXML formula check (GĐ10): starting data and per-criterion checks
    /// for E01 and E04 (both in the demo set of class K02). Runs once per exercise (only while it has no sheet template),
    /// so it also upgrades databases seeded before this feature.
    /// </summary>
    public static async Task SeedExcelAutoChecksAsync(ApplicationDbContext db, ILogger logger)
    {
        var targets = await db.PracticalExercises.Include(e => e.Checklists)
            .Where(e => e.OfficeApp == OfficeApp.Excel && e.SheetTemplate == null
                        && (e.Title.StartsWith("E01. ") || e.Title.StartsWith("E04. ")))
            .ToListAsync();
        if (targets.Count == 0) return;

        static string Sheet(params string[][] rows) => System.Text.Json.JsonSerializer.Serialize(new { cells = rows });

        foreach (var e in targets)
        {
            var c = e.Checklists.OrderBy(x => x.OrderIndex).ToList();
            if (c.Count < 3) continue;
            if (e.Title.StartsWith("E01. "))
            {
                e.SheetTemplate = Sheet(
                    ["STT", "Họ tên", "Toán", "Lý", "Hoá", "Tổng", "Trung bình"],
                    ["1", "Nguyễn An", "7", "8", "8", "", ""],
                    ["2", "Trần Bình", "6", "5.5", "7", "", ""],
                    ["3", "Lê Chi", "9", "8.5", "9.5", "", ""],
                    ["4", "Phạm Dũng", "4", "6", "5", "", ""]);
                e.Description += "\n(Có thể làm trực tiếp trên bảng tính của trang: cột F là Tổng, cột G là Trung bình.)";
                Set(c[0], "F2", "=SUM(C2:E2)||=C2+D2+E2", "23");
                Set(c[1], "G3", "=AVERAGE(C3:E3)||=ROUND(AVERAGE(C3:E3),2)||=F3/3||=ROUND(F3/3,2)", "6.17");
                Set(c[2], "G2", "=ROUND(AVERAGE(C2:E2),2)||=ROUND(F2/3,2)", "7.67");
            }
            else
            {
                e.SheetTemplate = Sheet(
                    ["Họ tên", "Điểm TB", "Kết quả", "Xếp loại"],
                    ["Nguyễn An", "8.5", "", ""],
                    ["Trần Bình", "6.8", "", ""],
                    ["Lê Chi", "4.5", "", ""],
                    ["Phạm Dũng", "5.5", "", ""]);
                e.Description += "\n(Có thể làm trực tiếp trên bảng tính của trang: cột C là Kết quả Đạt/Không đạt, cột D là Xếp loại.)";
                e.SolutionNote = "Gợi ý: =IF(B2>=5,\"Đạt\",\"Không đạt\"); =IF(B2>=8,\"Giỏi\",IF(B2>=6.5,\"Khá\",IF(B2>=5,\"TB\",\"Yếu\"))).";
                Set(c[0], "C4", "=IF(B4>=5,\"Đạt\",\"Không đạt\")||=IF(B4<5,\"Không đạt\",\"Đạt\")", "Không đạt");
                Set(c[1], "D2", null, "Giỏi");
                Set(c[2], "D4", null, "Yếu");
            }
        }
        await db.SaveChangesAsync();
        logger.LogInformation("Added online sheet and formula checks to {Count} demo Excel exercises.", targets.Count);

        static void Set(GradingChecklist item, string cell, string? formula, string? value)
        {
            item.CheckCell = cell;
            item.ExpectedFormula = formula;
            item.ExpectedValue = value;
        }
    }
}
