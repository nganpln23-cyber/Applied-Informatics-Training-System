# Báo cáo điều tra AI/API gợi ý đáp án

- **Ngày tra cứu:** 19/12/2026
- **Phạm vi:** toàn bộ mã nguồn `AppliedInformaticsTraining.Web` trên nhánh `integration/all-members` (commit `45434d2`)
- **Nguyên tắc:** giá chỉ lấy từ trang pricing / rate-limit chính thức của nhà cung cấp, ghi rõ link. Số nào không đọc được trên trang chính thức thì ghi **"chưa xác minh"**.

---

## 1. Hệ thống đang gọi AI nào?

| Mục | Hiện trạng |
|---|---|
| Nhà cung cấp | **Anthropic (Claude API)**, gọi qua SDK chính thức `Anthropic` (NuGet `Anthropic` 13.19.0, khai báo trong `AppliedInformaticsTraining.Web.csproj`) |
| Model | `claude-opus-5-5` (cấu hình `AI:Model` trong `appsettings.json`) |
| Endpoint | `POST https://api.anthropic.com/v1/messages` (bản beta `client.Beta.Messages.Create`, bật beta `server-side-fallback-2026-07-01` để tự chuyển model khi bị từ chối) |
| File tạo client | `Services/Implementations/AIClientProvider.cs`: một `AnthropicClient` dùng chung cho cả ứng dụng (singleton) |
| File gọi API | `Services/Implementations/AIService.cs` (cài đặt `IAssistantService`) |
| Chức năng dùng AI | (1) **Gợi ý** cho học viên (`GetHintAsync`, không lộ đáp án); (2) **Giải thích** sau khi đã trả lời (`ExplainAsync`); (3) **Soạn câu hỏi nháp** cho giáo viên (`DraftQuestionsAsync`) |
| Điểm vào | `Controllers/AssistantController.cs` (`POST /Assistant/Hint`, `POST /Assistant/Explain`, chỉ role Learner); `Areas/Instructor/Controllers/AiQuestionDraftsController.cs` |
| Theo dõi sử dụng | Bảng `AIUsageLogs` (token vào/ra, độ trễ, trạng thái); trang Admin → **Sử dụng AI** (`/Admin/AiUsage`) |
| Giới hạn trong app | `AI:MaxRequestsPerHour = 20` lượt/người/giờ, `MaxInputChars = 1000`, `TimeoutSeconds = 60` |
| Khi AI lỗi / chưa cấu hình | Trả về gợi ý soạn sẵn theo luật (`RuleBasedHint`, `RuleBasedExplanation`), trang không bị lỗi |

### Key lưu ở đâu? Có bị hardcode không?

- **Không có key nào bị hardcode.** Đã quét toàn bộ mã nguồn (`*.cs`, `*.json`, `*.js`, `*.cshtml`, `*.md`) và toàn bộ lịch sử git (`git log --all -S "sk-ant"`): không tìm thấy key.
- Key được đọc theo thứ tự: `AI:ApiKey` (User Secrets, **không commit**) → biến môi trường `ANTHROPIC_API_KEY`. Trong `appsettings.json`, `AI:ApiKey` đang để trống `""`.
- Trên máy này hiện **chưa cấu hình key** (không có `secrets.json`, không có biến môi trường). Vì vậy app đang chạy ở chế độ gợi ý soạn sẵn, và bảng `AIUsageLogs` chưa có số liệu token thật.

Cách cấu hình key (không commit):

```bash
cd AppliedInformaticsTraining.Web
dotnet user-secrets set "AI:ApiKey" "<key của bạn>"
# hoặc đặt biến môi trường ANTHROPIC_API_KEY trên máy chủ
```

---

## 2. Miễn phí hay trả phí? Free tier và giới hạn

### 2.1 Anthropic Claude API (đang dùng)

Nguồn: <https://platform.claude.com/docs/en/about-claude/pricing> và <https://platform.claude.com/docs/en/api/rate-limits> (tra cứu 19/12/2026).

- **Trả phí, không có free tier.** Trang pricing ghi: *"The Claude API has no free tier or self-serve trial, and new accounts don't include free credits."*
- Muốn dùng phải mua credit trong Claude Console, **tối thiểu 5 USD**. Các gói Claude Max / Ultra / Team có kèm credit API hằng tháng; gói Free / Pro thì không.

Giới hạn tốc độ ở bậc thấp nhất (Start tier), theo trang rate limits:

| Model | RPM | Input token/phút | Output token/phút |
|---|---|---|---|
| Claude Opus 5.5 | 4.000 | 2.000.000 | 400.000 |
| Claude Sonnet 5.5 | 4.000 | 2.000.000 | 400.000 |
| Claude Haiku 5.5 | 4.000 | 2.000.000 | 400.000 |

- Trần chi tiêu/tháng: Start 500 USD, Build 1.000 USD, Scale 200.000 USD.
- Tổ chức mới có thể bắt đầu ở **Evaluation tier**, giới hạn thấp hơn bảng trên (trang không công bố con số cụ thể của bậc này).
- Vượt giới hạn thì API trả HTTP 429 (`rate_limit_error`).

### 2.2 Google Gemini API (phương án thay thế, chưa tích hợp)

Nguồn: <https://aistudio.google.com/docs/pricing> và <https://aistudio.google.com/docs/rate-limits> (link cũ `ai.google.dev/gemini-api/docs/...` chuyển hướng 301 về đây; tra cứu 19/12/2026).

- **Có free tier** cho nhiều model, ví dụ *Gemini 3.1 Flash-Lite*, *Gemini 2.5 Flash-Lite* và *Gemini 3 Flash Preview*.
- **Lưu ý quan trọng:** ở free tier, Google ghi *"Content used to improve our products"*, nghĩa là dữ liệu gửi lên (câu hỏi, bài làm) có thể được Google dùng để cải thiện sản phẩm. Bản trả phí không có điều khoản này.
- **Giới hạn free tier (RPM / TPM / RPD) cho các model văn bản: chưa xác minh.** Trang rate-limits chỉ ghi số cho một vài model đặc thù (Live, Transcribe…). Với các model khác, trang chỉ nói giới hạn *"can be viewed in Google AI Studio"*, tức phải đăng nhập AI Studio mới xem được.
- Điều kiện lên bậc trả phí:

| Bậc | Điều kiện | Trần thanh toán |
|---|---|---|
| Tier 1 | Gắn billing; nếu trả trước thì mua tối thiểu (thường 5 USD) | 250 USD |
| Tier 2 | Đã nạp/trả tổng 100 USD (trả sau: chờ 3 ngày từ lần trả đầu tiên) | 2.000 USD |
| Tier 3 | Đã nạp/trả tổng 1.000 USD (trả sau: chờ 30 ngày) | 20.000–100.000+ USD |

---

## 3. Cách tính phí và thanh toán

| | Anthropic Claude | Google Gemini |
|---|---|---|
| Đơn vị tính | Theo **token**: input và output tính giá riêng, đơn vị USD / 1 triệu token (MTok) | Theo **token** input/output, USD / 1 triệu token |
| Thinking | Token suy nghĩ của model **tính như token output** | Giá output trên trang đã gồm phần thinking ("text and thinking") |
| Giảm giá | Prompt caching (đọc cache 0,05×–0,1× giá input); Batch API giảm 50% | Có batch và caching (chi tiết trên trang pricing) |
| Hình thức trả | **Trả trước:** mua credit, tối thiểu 5 USD; hoá đơn tính theo mức dùng thực tế hằng tháng | **Trả trước** (prepay) **hoặc trả sau** (postpay qua tài khoản Google Cloud Billing) |
| Phương thức | **Thẻ tín dụng quốc tế** (trang pricing: "Major credit cards are accepted"); doanh nghiệp có thể xin xuất hoá đơn | Tài khoản Google Cloud Billing (thẻ quốc tế) |
| Tiền tệ | USD | USD |

Bảng giá (text, chế độ chuẩn, không cache):

| Model | Input / 1M token | Output / 1M token | Free tier | Nguồn |
|---|---|---|---|---|
| Claude Opus 5.5 (đang dùng) | 4,00 USD | 20,00 USD | Không | Anthropic pricing |
| Claude Sonnet 5.5 | 2,00 USD | 10,00 USD | Không | Anthropic pricing |
| Claude Haiku 5.5 (prompt ≤ 100k token) | 0,10 USD | 0,50 USD | Không | Anthropic pricing |
| Gemini 3.1 Flash-Lite (trả phí) | 0,25 USD | 1,50 USD | Có | Gemini pricing |
| Gemini 2.5 Flash-Lite (trả phí) | 0,10 USD | 0,40 USD | Có | Gemini pricing |

> Ghi chú: Claude 4.7 trở lên dùng bộ tách token mới, tạo ra khoảng 30% token nhiều hơn so với model cũ cho cùng một đoạn văn bản (theo trang pricing). Tiếng Việt có dấu thường tốn nhiều token hơn tiếng Anh.

---

## 4. Ước tính chi phí cho một khoá học

### Kịch bản

- 1 lớp **40 học viên**, mỗi học viên dùng gợi ý **20 lần/buổi**, khoá học **15 buổi**.
- **Tổng số lượt gọi:** `N = 40 × 20 × 15 = 12.000` lượt/khoá.

### Giả định token cho mỗi lượt gợi ý

Ước lượng từ prompt thật trong `AIService.GetHintAsync`, chưa đo được vì chưa có key:

| Thành phần | Token ước tính |
|---|---|
| System prompt + hướng dẫn + câu hỏi + 4 đáp án (tiếng Việt) | **T_in ≈ 600** |
| Câu trả lời ≤ 120 từ tiếng Việt (~300) + thinking ở mức effort `low` (~400) | **T_out ≈ 700** |

### Công thức

```
Chi phí khoá học = N × (T_in × Giá_in + T_out × Giá_out) / 1.000.000
                 = 12.000 × (600 × Giá_in + 700 × Giá_out) / 1.000.000
                 = 7,2 × Giá_in + 8,4 × Giá_out      (USD)
```

Tức là cả khoá dùng **7,2 triệu token input** và **8,4 triệu token output**.

### Kết quả

| Model | Phép tính | Chi phí / khoá (1 lớp) | Chi phí / học viên |
|---|---|---|---|
| Claude Opus 5.5 (cấu hình hiện tại) | 7,2 × 4 + 8,4 × 20 | **≈ 196,80 USD** | ≈ 4,92 USD |
| Claude Sonnet 5.5 | 7,2 × 2 + 8,4 × 10 | **≈ 98,40 USD** | ≈ 2,46 USD |
| Claude Haiku 5.5 | 7,2 × 0,10 + 8,4 × 0,50 | **≈ 4,92 USD** | ≈ 0,12 USD |
| Gemini 3.1 Flash-Lite (trả phí) | 7,2 × 0,25 + 8,4 × 1,50 | **≈ 14,40 USD** | ≈ 0,36 USD |
| Gemini 2.5 Flash-Lite (trả phí) | 7,2 × 0,10 + 8,4 × 0,40 | **≈ 4,08 USD** | ≈ 0,10 USD |
| Gemini free tier | 0 | **0 USD**, nếu không vượt giới hạn (chưa xác minh) và chấp nhận dữ liệu bị dùng để cải thiện sản phẩm | 0 |

### Tải đỉnh

- Mỗi buổi lớp gọi khoảng `40 × 20 = 800` lượt. Nếu dồn vào 90 phút thì trung bình **~9 lượt/phút**, đỉnh có thể ~40 lượt/phút.
- Mức này thấp hơn rất nhiều so với giới hạn Start tier của Claude (4.000 RPM).
- Với Gemini free tier, **chưa xác minh** được 800 lượt/buổi có vượt giới hạn/ngày (RPD) hay không.
- Giới hạn trong app `MaxRequestsPerHour = 20` vừa khớp 20 lượt/buổi nếu buổi học kéo dài khoảng 1 giờ. Nếu một học viên dùng dồn trong cùng 1 giờ, lượt thứ 21 sẽ bị chặn (thân thiện, không lỗi).

### Cách đo lại số thật

Sau khi cấu hình key và chạy thử một buổi, mở Admin → **Sử dụng AI**: bảng `AIUsageLogs` ghi `InputTokens` / `OutputTokens` của từng lượt. Thay T_in, T_out trung bình thật vào công thức ở trên.

---

## 5. Đề xuất

Project đã tích hợp Claude, nên mục này so sánh phương án giữ nguyên với hai phương án thay thế:

| Tiêu chí | A. Giữ Claude, đổi gợi ý sang **Haiku 5.5** | B. **Gemini Flash-Lite**, dùng free tier khi demo | C. Giữ **Claude Opus 5.5** như hiện tại |
|---|---|---|---|
| Chi phí / khoá (1 lớp) | ≈ 5 USD | 0 USD (free) / ≈ 4–14 USD (trả phí) | ≈ 197 USD |
| Chất lượng gợi ý | Tốt cho gợi ý ngắn kiến thức tin học văn phòng | Tốt cho tác vụ đơn giản | Cao nhất, nhưng thừa so với nhu cầu gợi ý 120 từ |
| Độ khó tích hợp | **Rất thấp**: chỉ đổi `AI:Model`. Cần bỏ beta fallback ở phía server cho Haiku, vì Haiku 5.5 không hỗ trợ tính năng này | **Trung bình**: cần thêm provider mới. Không có SDK .NET chính thức trong project, nên phải gọi REST bằng `HttpClient` (không cần thêm thư viện) | Không phải làm gì |
| Dữ liệu học viên | Không dùng để huấn luyện | Free tier: **Google được dùng dữ liệu** | Không dùng để huấn luyện |
| Thanh toán | Thẻ quốc tế, trả trước | Thẻ quốc tế, trả trước hoặc trả sau | Thẻ quốc tế, trả trước |

**Khuyến nghị:**

- **Triển khai thật:** dùng phương án A (Claude Haiku 5.5) cho gợi ý và giải thích. Giữ Opus 5.5 (hoặc Sonnet 5.5) cho chức năng soạn câu hỏi nháp của giáo viên, vì lượt gọi ít mà cần chất lượng cao.
- **Demo đồ án không tốn tiền:** dùng phương án B (Gemini free tier). Nếu không có key nào thì app vẫn có sẵn gợi ý soạn theo luật.

Việc đổi model là **quyết định của nhóm**. Báo cáo này chỉ đưa số liệu; code sẽ không tự đổi model khi chưa được duyệt.

---

## 6. Lớp gọi AI theo dạng service/interface (Phần A.7, sẽ làm sau khi duyệt)

**Hiện trạng:** đã có `IAssistantService` và đã xử lý lỗi, timeout, giới hạn lượt, kèm gợi ý dự phòng. Nhưng `AIService` gọi thẳng SDK Anthropic, nên muốn đổi nhà cung cấp vẫn phải sửa code.

**Thiết kế đề xuất:**

```
IAssistantService (giữ nguyên, các controller không đổi)
   └── AIService: prompt, giới hạn lượt, log, gợi ý dự phòng (giữ nguyên logic)
          └── IAiTextProvider   ← interface mới
                 ├── AnthropicTextProvider  (chuyển code SDK hiện có vào đây)
                 ├── GeminiTextProvider     (HttpClient + REST, không thêm thư viện)
                 └── (không có key) → AIService dùng gợi ý soạn sẵn
```

- Cấu hình: thêm `AI:Provider` (`Anthropic` | `Gemini`) cùng các mục `AI:Anthropic:Model` và `AI:Gemini:Model`. Key đặt ở `AI:Anthropic:ApiKey` / `AI:Gemini:ApiKey` qua User Secrets hoặc biến môi trường. **Đổi nhà cung cấp chỉ cần sửa config.**
- `IAiTextProvider.CompleteAsync(system, prompt, maxTokens, json?)` trả về kết quả có trạng thái: `Ok`, `RateLimited` (429 / hết quota), `Timeout`, `Refused`, `Error`.
- `AIService` đổi từng trạng thái thành **thông báo tiếng Việt thân thiện** kèm gợi ý dự phòng. Không ném lỗi ra trang, và ghi `AIUsageLogs` như hiện nay.
- Hết quota hoặc gặp 429 thì hiển thị: "Trợ lý AI đang quá tải, đây là gợi ý có sẵn". Timeout thì hiển thị: "AI phản hồi chậm…".
