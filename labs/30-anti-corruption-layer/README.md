# Lab 30 — Anti-Corruption Layer: "API của cổng thanh toán quá kỳ quặc"

> Module 4 · ~3–4 giờ · Yêu cầu: Lab 25 (decorator), Lab 29 · Docker chỉ cần cho test đầu-cuối · Jira: `TECH-206`

## 🎫 Ticket

> **SF-3001** · Người báo: **chị Lan (Kế toán)** · Ưu tiên: **High**
>
> "Tháng này ShopFlow ký với **SaoPay** (cổng thẻ ATM/QR) và **VíXanh** (ví điện tử). Hiện kế toán phải mở trang quản trị của từng bên,
> thấy tiền về rồi **gọi API `POST /orders/{id}/payments` bằng tay**. Hôm qua mình gõ nhầm `1500000` thay vì `150000` — may mà hệ
> thống từ chối vì lệch số tiền."
>
> Bình luận của Tú (dev Ordering): "Đọc tài liệu SaoPay mà hoa mắt. Họ gọi lại mình bằng **GET** với query `sp_ResponseCode=00`,
> `sp_Amount=15000000` (đã **nhân 100**), mã đơn **bỏ dấu gạch**, chữ ký **HMAC-SHA512** trên các field đã sắp xếp. Mã `24` là khách
> huỷ, `51` là không đủ tiền… VíXanh thì **POST JSON**, `status: "SUCCESS"`, tiền **không** nhân 100, chữ ký **HMAC-SHA256**. Hoàn
> tiền qua SaoPay thì mã `91` là ngân hàng bận, `94` là yêu cầu trùng."
>
> Bình luận của chị Minh (Tech Lead): "Tự động ghi nhận thanh toán và hoàn tiền qua cổng thật. Nhưng:
> 1. **Không một mã `"00"` nào** được lọt vào Domain hay Application. Thêm nhà cung cấp thứ ba chỉ được thêm một thư mục.
> 2. Thông báo **không có chữ ký đúng** thì không được chạm vào đơn.
> 3. Nhà cung cấp **gửi lại** thông báo (họ chưa nhận được phản hồi) thì đơn chỉ được trả **một lần**.
> 4. Lỗi tạm thời của SaoPay khi hoàn tiền vẫn được **retry** bởi decorator của Lab 25, không sửa decorator."

**Bạn sẽ học:**
- **Anti-Corruption Layer (ACL)** = **Facade** + **Adapter** + **Translator**: mỗi phần làm gì, đặt ở đâu.
- Dịch **hai chiều**: mô hình ngoài → `PaymentResult` (vào), kết quả của ta → mã phản hồi riêng của từng nhà cung cấp (ra).
- Xác thực **chữ ký HMAC** của webhook/IPN, so sánh **constant-time**.
- **Idempotency** khi nhà cung cấp gửi lại thông báo.
- Typed `HttpClient` (`IHttpClientFactory`), test adapter HTTP bằng **fake server** (`HttpMessageHandler`).
- Test kiến trúc: mô hình của nhà cung cấp **không rò** ra ngoài thư mục ACL của nó.

## 🔍 Vì sao vấn đề này xảy ra

### Mô hình của người khác không phải mô hình của ta

Mỗi nhà cung cấp có **Bounded Context riêng** với ngôn ngữ riêng. Với SaoPay, "đã trả tiền" là `sp_ResponseCode=00`; với VíXanh là
`status=SUCCESS`. 150 000 ₫ với SaoPay là `"15000000"`, với VíXanh là `"150000"`. Mã đơn của ta là Guid có gạch; SaoPay chỉ nhận 32 ký
tự hex. Không ai sai cả: họ thiết kế cho **họ**.

Cách nhanh nhất là để use case đọc thẳng `fields["sp_ResponseCode"] == "00"`. Ngày đầu chạy được. Rồi:

- Thêm VíXanh → sửa use case, thêm `|| fields["status"] == "SUCCESS"`.
- SaoPay ra API v3, đổi tên field → sửa use case, sửa test domain.
- Ai đó quên `/ 100` ở một chỗ → đơn bị "trả" sai số tiền.

Domain và Application bị **"corrupt"**: chúng nói ngôn ngữ của người khác, và thay đổi theo nhịp của người khác.

### Ta không kiểm soát được phía bên kia

Đây là quan hệ **Customer/Supplier** mà ta là bên yếu (Lab 04 · Context Map): SaoPay không đổi API vì ShopFlow. Ta chỉ có hai lựa chọn:
**Conformist** (chấp nhận mô hình của họ vào trong nhà) hoặc **Anti-Corruption Layer** (dịch ở cửa). Với một thứ quan trọng như
tiền, và **hai** nhà cung cấp nói hai thứ tiếng, ACL là lựa chọn rõ ràng.

### Webhook là cánh cửa mở ra Internet

`GET /api/v1/payments/saopay/notifications?...` là URL công khai. Ai biết URL đều gọi được. Không kiểm tra chữ ký thì ai cũng có thể
"trả tiền" cho đơn của mình bằng một dòng `curl`. Và nhà cung cấp **gửi lại** khi không nhận được phản hồi đúng định dạng của họ —
xử lý không idempotent là trả đơn hai lần, ghi log thanh toán hai lần.

## 🛠️ Giải quyết

```
                     Ordering.Infrastructure/Payments/
  HTTP (SaoPay GET)   ┌────────────── SaoPay/ ───────────────┐
 ─────────────────▶  │ SaoPayNotifications  (Facade, IN)     │
  sp_ResponseCode=00  │   ├─ SaoPaySignature (HMAC-SHA512)    │      Application (ShopFlow's words only)
                      │   └─ SaoPayTranslator (Translator)    │ ──▶  PaymentResult.Succeeded / Declined
                      │ SaoPayPaymentGateway (Facade, OUT)    │ ◀──  IPaymentGateway.RefundAsync(OrderId, Money)
  HTTP (SaoPay API)   │   ├─ SaoPayTranslator                 │
 ◀─────────────────  │   └─ SaoPayClient    (Adapter: HTTP)  │
                      └───────────────────────────────────────┘
  HTTP (VíXanh POST)  ┌────────────── ViXanh/ ───────────────┐
 ─────────────────▶  │ ViXanhWebhooks (Facade) + Translator  │ ──▶  the SAME PaymentResult
                      └───────────────────────────────────────┘
```

| Phần | Lớp | Biết gì | Không biết gì |
|---|---|---|---|
| **Facade** | `SaoPayNotifications`, `SaoPayPaymentGateway`, `ViXanhWebhooks` | Thứ tự các bước: chữ ký → merchant → dịch | Chi tiết HTTP |
| **Adapter** | `SaoPayClient` | HTTP, JSON, ký request, lỗi transport | Ý nghĩa của mã `"00"` |
| **Translator** | `SaoPayTranslator`, `ViXanhTranslator` | Mã ↔ `PaymentResult`, x100, `TxnRef` ↔ `OrderId`, mã phản hồi | HTTP, database |
| **Mô hình ngoài** | `SaoPayWire.cs` (`internal`) | Field đúng như tài liệu nhà cung cấp | — |

### Bước 1: Mô hình trong — `PaymentResult` (Application)

```csharp
public abstract record PaymentResult(OrderId OrderId)
{
    public sealed record Succeeded(OrderId OrderId, Money Amount, string ProviderReference) : PaymentResult(OrderId);
    public sealed record Declined(OrderId OrderId, PaymentDeclineReason Reason) : PaymentResult(OrderId);
}
public enum PaymentDeclineReason { CancelledByCustomer, InsufficientFunds, SuspectedFraud, Other }
```

- Dùng **kiểu của ta**: `OrderId`, `Money` (Lab 06). Không `string responseCode`, không `long amountTimes100`.
- `PaymentDeclineReason` chỉ có những lý do **ShopFlow xử lý khác nhau**. SaoPay có hàng chục mã; mã nào ta không phân biệt thì về
  `Other`. Mô hình trong **nhỏ hơn** mô hình ngoài — đó là điểm mạnh, không phải thiếu sót.
- `ProviderReference` là chuỗi **không mang nghĩa** với ta (để đối soát), nên giữ nguyên là chấp nhận được.

Thêm hai port ở Application:

- `IPaymentNotificationChannel` — facade cho chiều **vào**: `Read(fields) → Result<PaymentResult>` và `Acknowledge(Result) → object`
  (body mà nhà cung cấp chờ).
- `IPaymentGateway` (đã có từ Lab 16/25) — chiều **ra**. Thêm `PaymentRefusedException`: nhà cung cấp trả lời **"không"** (khác
  `PaymentGatewayUnavailableException` = chưa làm gì, thử lại được).

### Bước 2: Use case `RecordPayment` — không có mã nhà cung cấp nào

```csharp
switch (command.Payment)
{
    case PaymentResult.Succeeded paid:
        if (order.Status is not (OrderStatus.Draft or OrderStatus.AwaitingPayment or OrderStatus.Cancelled)
            && paid.Amount == order.AmountDue)
            return Result.Success();                 // re-sent notification: already recorded
        var confirmed = order.ConfirmPayment(paid.Amount);
        ...
    case PaymentResult.Declined declined:
        _logger.LogInformation(...);                 // no money moved; the order keeps waiting
        return Result.Success();
}
```

- Domain **không đổi một dòng**: vẫn là `order.ConfirmPayment(Money)` từ Lab 21. Quy tắc "đúng số tiền" vẫn ở aggregate.
- **Idempotency**: thông báo gửi lại cho đơn đã trả đúng số tiền → `Success` (để nhà cung cấp nhận "OK" và ngừng gửi), không gọi domain lần
  hai. Không cần inbox như Lab 28 vì trạng thái đơn **tự nó** cho biết đã xử lý chưa.

### Bước 3: Translator SaoPay — nơi duy nhất biết `"00"`

```csharp
internal static PaymentResult ToPaymentResult(SaoPayNotification n) => n.ResponseCode switch
{
    "00" => new PaymentResult.Succeeded(FromTxnRef(n.TxnRef), FromSaoPayAmount(n.Amount), n.TransactionNo),
    "24" => new PaymentResult.Declined(orderId, PaymentDeclineReason.CancelledByCustomer),
    "51" => new PaymentResult.Declined(orderId, PaymentDeclineReason.InsufficientFunds),
    "07" => new PaymentResult.Declined(orderId, PaymentDeclineReason.SuspectedFraud),
    _    => new PaymentResult.Declined(orderId, PaymentDeclineReason.Other),
};
public static Money FromSaoPayAmount(string amount) => Money.Vnd(long.Parse(amount, NumberStyles.None, ...) / 100m);
```

Dịch cả **chiều ra**:

- `ToAcknowledgement(Result)`: `Success` → `RspCode "00"`; chữ ký sai → `"97"`; không có đơn → `"01"`; lệch tiền → `"04"`; đã xác nhận
  → `"02"`. Mã lỗi của **ta** (`order.amount_mismatch`) thành mã của **họ**.
- `EnsureRefunded(response)`: `"00"`/`"94"` → xong; `"75"`, `"91"`, `"99"` → `PaymentGatewayUnavailableException` (decorator retry của
  Lab 25 thử lại); mã khác → `PaymentRefusedException` (không retry).

Translator là **hàm thuần** → test như domain, không cần HTTP.

### Bước 4: Chữ ký HMAC — kiểm tra **trước** khi đọc field nào

```csharp
public static string Sign(IEnumerable<KeyValuePair<string, string>> fields, string secretKey)
{
    var data = string.Join('&', fields
        .Where(f => f.Key.StartsWith("sp_") && f.Key != HashField && !string.IsNullOrEmpty(f.Value))
        .OrderBy(f => f.Key, StringComparer.Ordinal)
        .Select(f => $"{f.Key}={Uri.EscapeDataString(f.Value)}"));
    return Convert.ToHexStringLower(HMACSHA512.HashData(Encoding.UTF8.GetBytes(secretKey), Encoding.UTF8.GetBytes(data)));
}
public static bool IsValid(...) => ... CryptographicOperations.FixedTimeEquals(expected, received);
```

- Sắp xếp **ordinal**, không theo culture: `OrderBy(f => f.Key)` mặc định có thể cho thứ tự khác trên máy khác ngôn ngữ.
- `FixedTimeEquals`: so sánh `==` dừng ở byte sai đầu tiên → kẻ tấn công đo thời gian để đoán dần chữ ký.
- Facade kiểm tra theo thứ tự: **chữ ký** → đủ field → **merchant code** đúng của ta → dịch. Thông báo không ký đúng thì không bao giờ
  được parse, chứ đừng nói chạm vào đơn.
- **Secret không nằm trong git**: `Payments:SaoPay:SecretKey` đọc từ `dotnet user-secrets` / biến môi trường
  `Payments__SaoPay__SecretKey`. Không có secret → nhà cung cấp đó **không được nối** (URL trả 404). Test dùng giá trị
  `saopay-test-secret`.

### Bước 5: Adapter HTTP + facade chiều ra (hoàn tiền)

```csharp
public sealed class SaoPayClient(HttpClient http, SaoPayOptions options)   // typed HttpClient
{
    internal async Task<SaoPayRefundResponse> RefundAsync(SaoPayRefundRequest unsigned, CancellationToken ct)
    {
        var request = unsigned with { SecureHash = SaoPaySignature.Sign(unsigned.SignedFields(), options.SecretKey) };
        try { response = await http.PostAsJsonAsync("merchant/refund", request, ct); }
        catch (HttpRequestException e) { throw new PaymentGatewayUnavailableException(...); }   // never reached SaoPay
        catch (TaskCanceledException e) when (!ct.IsCancellationRequested) { throw new TimeoutException(...); }   // MAY have paid
        ...
    }
}
```

- Adapter chỉ đổi **lỗi transport** sang lỗi của ta. Đây là phân biệt quan trọng từ Lab 25: **không kết nối được** (chưa trả tiền, retry
  an toàn) khác **timeout** (có thể đã trả, không retry).
- `SaoPayPaymentGateway : IPaymentGateway` là facade: dựng `SaoPayRefundRequest` qua translator (`TxnRef`, `Amount` x100, `CreateDate`
  giờ GMT+7, `RequestId` mới), gửi qua adapter, dịch câu trả lời qua `EnsureRefunded`.
- DI: `AddHttpClient<SaoPayClient>(...)` + `AddTransient<IPaymentGateway, SaoPayPaymentGateway>()`. Typed client là **transient**;
  giữ nó trong singleton thì nó không theo kịp thay đổi DNS (xem 📚 IHttpClientFactory). Decorator Lab 25 (`Logging`, `Retrying`) bọc
  ngoài **y nguyên**.
- Chỉ khi cấu hình có `Payments:SaoPay:ApiBaseUrl` thì SaoPay mới thành gateway hoàn tiền; không có thì vẫn dùng `InMemoryPaymentGateway`
  (môi trường dev, test cũ không đổi).

### Bước 6: VíXanh — ACL thứ hai, cùng `PaymentResult`

`ViXanhWebhooks` + `ViXanhTranslator`: JSON, `"SUCCESS"`/`"CANCELLED"`/`"INSUFFICIENT_BALANCE"`, tiền nguyên, `partnerRef` có gạch,
HMAC-SHA256 trên danh sách field cố định, phản hồi `{ returnCode: 1 }`. Thêm VíXanh **không sửa** `RecordPaymentHandler`, `Order`, hay
endpoint. Test `Two_providers_two_languages_one_meaning` chứng minh: hai thông báo trông chẳng giống nhau, ra cùng một sự thật.

### Bước 7: Endpoint chỉ là ống dẫn

```csharp
notifications.MapGet("/", FromQueryString);    // SaoPay: GET ?sp_...
notifications.MapPost("/", FromJsonBody);      // VíXanh: POST {...}

var channel = channels.FirstOrDefault(c => c.Provider == provider);   // "saopay" | "vixanh"
var read = channel.Read(fields);
var outcome = read.IsSuccess ? await dispatcher.SendAsync(new RecordPaymentCommand(read.Value), ct) : Result.Failure(read.Error);
return TypedResults.Ok(channel.Acknowledge(outcome));
```

- Endpoint **không đọc field nào** của nhà cung cấp.
- Luôn trả **HTTP 200** với body theo định dạng của nhà cung cấp (kể cả khi từ chối): đó là giao thức của **họ**. Problem Details (Lab 19)
  dành cho client của **ta**.

### Bước 8: Test

| Test | Kiểm tra |
|---|---|
| `PaymentAclTests` (20) | Translator + facade thuần: `00` → Succeeded, ÷100, mã từ chối → lý do của ta, chữ ký sai/sửa field/sai merchant → lỗi, mã phản hồi SaoPay |
| `RecordPaymentTests` (6) | Đường vào đầy đủ không HTTP: trả đơn, VíXanh cùng use case, từ chối, gửi lại 2 lần, sai số tiền, thông báo giả |
| `SaoPayRefundTests` (4) | **Fake SaoPay server** (`HttpMessageHandler`): request đúng định dạng + ký đúng; `91` → retry; 503 → retry rồi bỏ; mã từ chối → không retry |
| `PaymentNotificationApiTests` (4) | HTTP thật: GET SaoPay, POST VíXanh, IPN giả → `97`, nhà cung cấp lạ → 404 |
| `ModuleBoundaryTests.A_payment_provider_s_model_stays_inside_its_anti_corruption_layer` | Không lớp nào ngoài `Payments.SaoPay` / `Payments.ViXanh` (trừ composition root) dùng kiểu của chúng — quét cả chữ ký lẫn IL thân hàm |

Fake server cho phép test adapter thật (serialize, ký, map status code) mà không cần mạng — đúng điều Fowler nói về Gateway: thay phần
kết nối bằng stub.

### `start/`: bạn làm gì

`start/` = `solution/` với 5 `// TODO Lab 30`. VíXanh để nguyên làm **mẫu** để bạn đọc.

1. `SaoPayTranslator.FromSaoPayAmount` — bỏ x100.
2. `SaoPayTranslator.ToPaymentResult` — mã SaoPay → `PaymentResult`.
3. `SaoPayTranslator.EnsureRefunded` — mã hoàn tiền → xong / `PaymentGatewayUnavailableException` / `PaymentRefusedException`.
4. `SaoPayNotifications.Read` — kiểm tra chữ ký **trước tiên**.
5. `RecordPaymentHandler` — use case, có idempotency.

Ban đầu: build xanh, **21 test đỏ**. Làm xong cả 5 → xanh hết.

## ⚖️ So sánh phương án

### Conformist hay Anti-Corruption Layer?

| | Conformist | ACL |
|---|---|---|
| Chi phí ban đầu | Thấp | Cao hơn (thêm lớp, test) |
| Nhà cung cấp đổi API | Sửa khắp nơi dùng mô hình đó | Sửa một thư mục |
| Thêm nhà cung cấp | Mô hình trộn lẫn (`if provider == …`) | Thêm một ACL, use case không đổi |
| Phù hợp khi | Mô hình ngoài **tốt**, phổ biến, ta không có lý do dịch (vd. ISO 4217, kiểu `DateTimeOffset`) | Mô hình ngoài khác ngữ nghĩa, kỳ quặc, hoặc nhiều nhà cung cấp |

Fowler cảnh báo chiều ngược lại: đừng dịch một từ vựng **đã phổ biến** chỉ vì không thích tên. Ở đây `"00"` không phải từ vựng của ai trong
ShopFlow cả, nên dịch.

### ACL đặt ở đâu?

| Vị trí | Ưu | Nhược |
|---|---|---|
| **Trong Infrastructure của module** (lab này) | Đơn giản, cùng deploy, test nhanh | Mỗi module cần thanh toán phải dùng chung qua port |
| Module/service riêng "Payments" | Nhiều module/service dùng chung; nhóm riêng sở hữu | Thêm một hop mạng (độ trễ), thêm thứ phải vận hành, scale, giám sát (Azure ACL pattern) |
| Trong domain (ví dụ `Order.ApplySaoPayResult`) | — | Chính là "corrupt" mà ta tránh |

Hôm nay chỉ Ordering cần thanh toán → đặt trong `Ordering.Infrastructure`. Khi có module thứ hai cần, tách thành module Payments với
contract riêng (Lab 27) — các ACL chuyển theo nguyên thư mục.

### Facade, Adapter, Translator, Gateway — tên nào?

- **Adapter** (GoF): làm một interface **có sẵn** dùng được, thường bọc **một** đối tượng. Ở đây: `SaoPayClient` bọc `HttpClient`.
- **Facade** (GoF): một interface **mới, đơn giản hơn** cho cả một cụm. Ở đây: `SaoPayNotifications.Read` gói chữ ký + parse + dịch.
- **Translator** (DDD): đổi khái niệm của mô hình này sang mô hình kia. Ở đây: `SaoPayTranslator`.
- **Gateway** (Fowler, PoEAA): đối tượng bọc truy cập tới hệ thống ngoài, **do phía client viết cho chính mình**, nói ngôn ngữ của ta.
  `IPaymentGateway` + `SaoPayPaymentGateway` chính là một Gateway; ACL là Gateway có **dịch mô hình** nghiêm túc.

Trong phỏng vấn, nói được **vai trò** quan trọng hơn tên lớp.

### Webhook/IPN: tin nội dung, hay hỏi lại nhà cung cấp?

| Cách | Khi nào |
|---|---|
| **Xác thực chữ ký** rồi tin nội dung (lab này) | Nhà cung cấp ký mọi thông báo; nhanh, không phụ thuộc API của họ còn sống |
| Chỉ nhận id rồi **gọi API tra cứu** giao dịch | Nhà cung cấp không ký, hoặc số tiền lớn cần chắc chắn tuyệt đối |
| Cả hai + **chặn replay** theo timestamp | Webhook có timestamp trong chữ ký (Stripe mặc định chấp nhận lệch 5 phút) |

SaoPay của lab không có timestamp trong chữ ký; replay một thông báo cũ chỉ "trả lại" đơn đã trả → idempotency của use case đã xử lý.

### Mã phản hồi không biết: từ chối hay coi là lỗi?

`ToPaymentResult` cho mọi mã lạ về `Declined(Other)` → đơn vẫn chờ, **không bao giờ** "trả nhầm". Ngược lại, `EnsureRefunded` coi mã lạ
là `PaymentRefusedException` (người xem lại) chứ không retry: retry một yêu cầu **trả tiền đi** mà không hiểu kết quả là cách nhanh nhất
để hoàn tiền hai lần. Nguyên tắc: với tiền, giá trị mặc định là **an toàn nhất**, không phải "lạc quan nhất".

## 💥 Break & Fix

Cả bốn kịch bản đã chạy thật trên bản copy của `solution/` (bộ test nhanh, 580 test).

**Kịch bản 1 (từ SPEC): "đọc mã `00` ngay ở endpoint cho nhanh".** Trong `PaymentEndpoints.Handle`, thay `channel.Read(fields)` bằng:

```csharp
Result<PaymentResult> read = fields.GetValueOrDefault("sp_ResponseCode") == "00"
    ? new PaymentResult.Succeeded(SaoPayTranslator.FromTxnRef(fields["sp_TxnRef"]),
                                  SaoPayTranslator.FromSaoPayAmount(fields["sp_Amount"]), fields["sp_TransactionNo"])
    : new PaymentResult.Declined(new OrderId(Guid.Empty), PaymentDeclineReason.Other);
```

```
total: 580, failed: 4
ModuleBoundaryTests.A_payment_provider_s_model_stays_inside_its_anti_corruption_layer
ApiLayerConventionTests.Endpoints_never_touch_aggregates_repositories_or_EF
PaymentNotificationApiTests.A_forged_SaoPay_IPN_is_answered_97_and_pays_nothing
PaymentNotificationApiTests.VíXanh_webhook_pays_the_order_through_the_same_use_case
```

Ba hậu quả: VíXanh không bao giờ được ghi nhận (không có `sp_ResponseCode`), IPN **giả** trả được đơn (bỏ qua chữ ký), và kiến trúc đổ
(endpoint biết kiểu của SaoPay). Đổi nhà cung cấp lúc này là sửa endpoint, use case… **Fix:** endpoint chỉ gọi `channel.Read`.

**Kịch bản 2: quên ÷100.** Trong `SaoPayTranslator.FromSaoPayAmount`, bỏ `/ 100m`:

```
total: 580, failed: 7
PaymentAclTests.SaoPay_00_is_a_successful_payment_and_its_amount_is_divided_by_100
PaymentAclTests.Two_providers_two_languages_one_meaning
RecordPaymentTests.A_successful_SaoPay_payment_confirms_the_order
RecordPaymentTests.A_payment_of_the_wrong_amount_does_not_pay_the_order
PaymentNotificationApiTests.SaoPay_IPN_pays_the_order_and_gets_its_own_acknowledgement
(+ 2 test khác)
```

Aggregate từ chối (`order.amount_mismatch`) nên không ai bị trả sai — **nhờ quy tắc ở domain** (Lab 21). Nhưng mọi đơn SaoPay kẹt ở
`AwaitingPayment` và SaoPay nhận `04`. Lỗi nằm gọn trong **một** hàm của translator nên test thuần bắt ngay. **Fix:** chia 100 ở đúng
một chỗ.

**Kịch bản 3: bỏ kiểm tra chữ ký.** Xoá hai dòng `if (!SaoPaySignature.IsValid(...)) return PaymentErrors.InvalidSignature;`:

```
total: 580, failed: 4
PaymentAclTests.A_SaoPay_notification_changed_after_signing_is_refused
PaymentAclTests.A_SaoPay_notification_signed_with_another_key_is_refused
RecordPaymentTests.A_forged_notification_never_reaches_the_order
PaymentNotificationApiTests.A_forged_SaoPay_IPN_is_answered_97_and_pays_nothing
```

Ai cũng `curl` được URL công khai để "trả" đơn của mình. **Fix:** chữ ký là bước **đầu tiên** của facade.

**Kịch bản 4: mã `91` không dịch sang lỗi của ta.** Trong `EnsureRefunded`, đổi `PaymentGatewayUnavailableException` thành
`InvalidOperationException`:

```
total: 580, failed: 1
SaoPayRefundTests.SaoPay_s_bank_busy_code_is_our_unavailable_so_the_refund_is_retried
```

Decorator retry của Lab 25 chỉ biết `PaymentGatewayUnavailableException` — đúng như mong muốn: nó **không được** biết mã `91`. Không dịch
thì lỗi tạm thời thành lỗi vĩnh viễn, khách không được hoàn tiền. **Fix:** ACL dịch cả **lỗi**, không chỉ dữ liệu.

## 🔭 Quan sát

1. Đặt secret demo bằng biến môi trường (chỉ phiên PowerShell này; không ghi vào file nào trong git) rồi chạy API:

   ```powershell
   $env:Payments__SaoPay__SecretKey = "saopay-local-secret"; dotnet run --project labs/30-anti-corruption-layer/solution/src/ShopFlow.Bootstrapper
   ```

   (Muốn lưu lâu hơn: `dotnet user-secrets init` cho Bootstrapper rồi `dotnet user-secrets set "Payments:SaoPay:SecretKey" "…"`.)

2. Tạo đơn (`POST /api/v1/orders`), ghi lại `id` và `amountDue`.
3. Tạo URL IPN đã ký bằng test: đặt breakpoint trong `PaymentNotificationApiTests.SaoPayQuery` hoặc viết vài dòng C# script gọi
   `SaoPaySignature.Sign(...)`. Gọi `GET /api/v1/payments/saopay/notifications?...` → body `{"rspCode":"00","message":"Confirm Success"}`;
   `GET /api/v1/orders/{id}` → `Paid`.
4. Gọi lại **đúng URL đó** → vẫn `00`, đơn không đổi (idempotent). Đổi `sp_Amount` mà không ký lại → `97`.
5. Mở log: `Payment for order … declined: InsufficientFunds` khi gửi mã `51` — log nói ngôn ngữ của ta, không phải `51`.

## ✅ Kiểm chứng

```powershell
dotnet test --solution labs/30-anti-corruption-layer/solution/ShopFlow.slnx -- --filter-not-trait "Category=Integration" --ignore-exit-code 8
```

```powershell
dotnet test --solution labs/30-anti-corruption-layer/solution/ShopFlow.slnx
```

- Không Docker: **580/580** xanh.
- Có Docker (PostgreSQL + RabbitMQ qua Testcontainers): **621/621** xanh.
- `start/`: build xanh, **21** test nhanh đỏ (5 TODO).

## 🎤 Góc phỏng vấn

**1. Anti-Corruption Layer là gì, khác Adapter thế nào?**
ACL là một **lớp** (thường gồm facade, adapter, translator) đứng giữa hai Bounded Context khác ngữ nghĩa, dịch mô hình của bên kia sang
mô hình của ta để mô hình của ta không bị "nhiễm". Adapter chỉ là một pattern đổi **interface**; ACL đổi **khái niệm** (mã `"00"` → "đã
thanh toán", x100 → `Money`), và thường gồm cả adapter bên trong.

**2. Khi nào KHÔNG cần ACL?**
Khi hai bên không khác ngữ nghĩa đáng kể, hoặc mô hình bên kia là chuẩn phổ biến mà ta sẵn sàng theo (Conformist). ACL tốn chi phí:
thêm lớp, thêm test, nếu tách thành service thì thêm độ trễ và thứ phải vận hành.

**3. Translator có được chứa business rule không?**
Không. Nó chỉ dịch. "Số tiền phải khớp" là rule của `Order`; "đơn đã trả thì bỏ qua thông báo trùng" là của use case. Translator chứa
rule thì rule bị nhân bản theo số nhà cung cấp.

**4. Bạn xác thực webhook thế nào?**
HMAC trên payload (hoặc các field theo thứ tự quy định) với secret dùng chung; so sánh **constant-time**; kiểm tra merchant/account id;
nếu có timestamp thì từ chối thông báo quá cũ (chống replay). Secret từ secret store, không trong code. Kiểm chữ ký **trước** khi parse
nghiệp vụ.

**5. Nhà cung cấp gửi một thông báo 3 lần. Làm sao đơn chỉ được trả một lần?**
Handler idempotent: trạng thái đơn cho biết đã ghi nhận chưa (đơn đã `Paid` với đúng số tiền → trả OK, không làm gì). Nếu trạng thái
không đủ để phân biệt thì lưu id giao dịch/event đã xử lý (inbox, Lab 28). Và **luôn** trả phản hồi đúng định dạng để họ ngừng gửi.

**6. Vì sao không dùng `==` để so chữ ký?**
So sánh chuỗi dừng ở ký tự sai đầu tiên → thời gian phản hồi lộ ra số ký tự đúng → kẻ tấn công đoán dần. `CryptographicOperations.FixedTimeEquals`
mất thời gian chỉ phụ thuộc độ dài.

**7. Gọi API hoàn tiền bị timeout. Retry không?**
Không tự động. Timeout nghĩa là **không biết** — có thể tiền đã đi. Chỉ retry khi chắc chắn chưa làm gì (không kết nối được, 503,
mã "bận" mà nhà cung cấp tài liệu hoá là chưa xử lý). Muốn retry timeout thì cần idempotency key phía nhà cung cấp (SaoPay: cùng
`RequestId` → `94`).

**8. Test code gọi HTTP bên ngoài thế nào?**
Ba tầng: translator thuần (unit), adapter với **fake server** (`HttpMessageHandler` hoặc WireMock) để kiểm serialize/ký/map status,
và contract test/sandbox của nhà cung cấp trong pipeline riêng. Không gọi mạng thật trong test nhanh.

**9. Làm sao chắc đồng đội không dùng `"00"` ở chỗ khác?**
Mô hình ngoài để `internal` trong thư mục ACL; test kiến trúc cấm mọi kiểu ngoài thư mục đó (trừ composition root) tham chiếu tới kiểu
của nhà cung cấp; code review. Use case nhận `PaymentResult` nên không có gì để so với `"00"`.

**10. ACL nên ở trong module hay thành service riêng?**
Bắt đầu trong Infrastructure của module cần nó. Tách thành module/service khi nhiều nơi cần cùng nhà cung cấp, hoặc ACL cần scale/vận
hành riêng — chấp nhận thêm độ trễ và một thứ phải giám sát. ACL tạm thời (trong lúc migrate hệ cũ) thì lên kế hoạch gỡ bỏ.

## 📚 Đọc thêm

- ⭐ [Anti-Corruption Layer pattern — Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer)
  — vấn đề, khi nào dùng/không dùng, chi phí (độ trễ, vận hành), ACL tạm thời hay lâu dài, kiểm tra input ở ranh giới tin cậy.
- ⭐ [Gateway — Martin Fowler](https://martinfowler.com/articles/gateway-pattern.html) — bọc hệ thống ngoài bằng interface theo ngôn
  ngữ của ta; chỉ chứa logic dịch; Gateway vs Facade vs Adapter; Conformist vs ACL; stub để test.
- [Adapter — refactoring.guru](https://refactoring.guru/design-patterns/adapter) · [Facade — refactoring.guru](https://refactoring.guru/design-patterns/facade)
  — hai pattern bên trong một ACL, so sánh với nhau và với Decorator.
- [Receive Stripe events in your webhook endpoint — Stripe Docs](https://docs.stripe.com/webhooks) — webhook ngoài đời thật: chữ ký,
  retry tới 3 ngày, event trùng, không đảm bảo thứ tự, trả 2xx nhanh.
- [Use the IHttpClientFactory — .NET](https://learn.microsoft.com/en-us/dotnet/core/extensions/httpclient-factory) — typed client,
  vòng đời handler, socket exhaustion, typed client bị "giam" trong singleton.
- [CryptographicOperations.FixedTimeEquals — .NET API](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.cryptographicoperations.fixedtimeequals)
  — so sánh MAC không lộ thời gian.

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| Chữ ký luôn sai dù secret đúng | Sắp xếp field theo culture, hoặc encode khác tài liệu | `StringComparer.Ordinal`, `Uri.EscapeDataString`, bỏ field rỗng và `sp_SecureHash` |
| Chữ ký sai chỉ khi giá trị có dấu cách/tiếng Việt | Ký trên giá trị đã decode thay vì cách nhà cung cấp quy định | Làm đúng tài liệu; test với `sp_OrderInfo` có dấu cách |
| Đơn kẹt `AwaitingPayment`, SaoPay nhận `04` | Quên ÷100 (💥 2) | Chỉ dịch tiền trong translator |
| Đơn bị "trả" bởi request giả | Không kiểm chữ ký (💥 3) | Chữ ký là bước đầu tiên |
| SaoPay gửi lại IPN mãi | Trả HTTP 4xx/Problem Details thay vì body họ chờ | Luôn 200 + `Acknowledge(outcome)` |
| Gửi lại IPN → lỗi `order.not_awaiting_payment` | Use case không idempotent | Đơn đã trả đúng số tiền → `Success` |
| Hoàn tiền lỗi tạm thời không retry | Mã `91` không thành `PaymentGatewayUnavailableException` (💥 4) | Dịch lỗi trong `EnsureRefunded` |
| Hoàn tiền hai lần | Retry khi timeout | Timeout → `TimeoutException`, không retry (Lab 25) |
| Gateway không theo kịp thay đổi DNS của nhà cung cấp | Inject typed client vào singleton (bị "giam") | Gateway dùng typed client đăng ký **transient** |
| URL `/payments/saopay/notifications` trả 404 | Chưa cấu hình `Payments:SaoPay:SecretKey` | `dotnet user-secrets set …` hoặc biến môi trường |
| Test kiến trúc ACL không bắt được code trong `async` method | Thân hàm async nằm trong state machine `<Method>d__N` | Quét cả kiểu lồng, quy về kiểu ngoài cùng |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu (tiếng Anh), đạt **≥ 25/30**.
