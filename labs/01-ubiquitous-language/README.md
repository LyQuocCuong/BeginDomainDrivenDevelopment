# Lab 01 — Ubiquitous Language: "Sales và Kho cùng nói 'đơn hàng confirmed' nhưng hiểu khác nhau"

> Module 0 · ~2 giờ · Yêu cầu: Lab 00 · Jira: `TECH-177`

## 🎫 Ticket

> **SF-1002** · Người báo: **Linh (PO)** · Ưu tiên: **High**
>
> "Hôm qua họp **2 tiếng** chỉ để cãi nhau 'đơn confirmed' là gì. Với mình, khách bấm Đặt hàng là confirmed. Với chị Hoa,
> confirmed là đã trả tiền. Màn hình kho hiện 'confirmed' cho đơn chưa trả tiền → kho đóng gói **40 đơn** rồi phải dỡ ra.
> Code thì toàn `Status = 3`, `ProcessData(data, 2)`, lỗi `ERR_02` — không ai đọc được. Làm ơn cho cả team **một
> ngôn ngữ chung**, và code phải nói đúng ngôn ngữ đó."

**Nhiệm vụ:** từ ghi chép cuộc họp ([`start/docs/interview-notes.md`](start/docs/interview-notes.md)), xây **glossary**
cho Ordering, rồi **viết lại code** để code dùng đúng các từ đó. Test kiểm tra ngôn ngữ (`UbiquitousLanguageTests`) phải
xanh.

## 🔍 Vì sao vấn đề này xảy ra

### Mỗi nhóm có "phương ngữ" riêng — và dev có thêm một phương ngữ nữa

Ở ShopFlow có ít nhất 4 thứ tiếng cho cùng một đơn hàng:

| Người nói | Họ nói | Ý họ là |
|---|---|---|
| Linh (PO / Sales) | "đơn confirmed" | khách đã bấm Đặt hàng |
| Chị Hoa (Kho) | "đơn confirmed" | đã trả tiền, được soạn hàng |
| Anh Nam (Kế toán) | "đã thanh toán" | tiền nhận **khớp đúng** tổng đơn |
| Dev | `Status = 3`, `ProcessData(type 2)`, `CheckFlag` | …tuỳ người viết |

Mỗi lần dịch giữa các thứ tiếng là một lần **mất nghĩa**. Bug "kho đóng gói đơn chưa trả tiền" không do code sai cú
pháp — nó do **từ "confirmed" có hai nghĩa** và code chọn nhầm một nghĩa.

### Ubiquitous Language

**Ubiquitous Language** (Eric Evans) là ngôn ngữ **chung, chặt chẽ** giữa dev và domain expert, **dựa trên domain model**
và được dùng **ở mọi nơi**: trong cuộc họp, ticket, tài liệu, tên class, tên method, tên test, message lỗi.

- **Chặt chẽ:** một từ = một nghĩa (trong một context). Phần mềm không chịu được sự mơ hồ.
- **Ở mọi nơi:** nếu trong họp nói "đặt hàng" mà code viết `Submit`, ngôn ngữ đã gãy.
- **Tiến hoá:** khi hiểu domain sâu hơn, ngôn ngữ đổi → code đổi theo (refactor tên là việc bình thường).
- **Là công cụ kiểm tra model:** nói to câu "khi khách **xác nhận thanh toán** với số tiền thiếu thì…" với anh Nam —
  nếu câu nghe kỳ, model đang sai.

### Code phải nói ngôn ngữ đó

```csharp
// ❌ Ngôn ngữ của dev — domain expert không đọc được, và "3" là nghĩa nào của "confirmed"?
manager.ProcessData(data, 2, value);
if (manager.CheckFlag(data)) { /* warehouse may pick */ }
throw new InvalidOperationException("ERR_02");
```

```csharp
// ✅ Ngôn ngữ của ShopFlow — đọc to lên được trong cuộc họp
order.ConfirmPayment(amountReceived);
if (order.IsReadyForFulfillment) { /* warehouse may pick */ }
throw new OrderingRuleViolation("The amount received must match the order total.");
```

Quy tắc đặt tên rút ra:

| Thứ trong code | Đặt tên theo | Ví dụ ShopFlow |
|---|---|---|
| Class / record | **Danh từ** domain expert dùng | `Order`, `OrderLine`, `OrderStatus` |
| Method thay đổi trạng thái | **Động từ** nghiệp vụ | `Place()`, `ConfirmPayment()`, `Cancel()` |
| Trạng thái | Tên trạng thái, **không** số | `OrderStatus.AwaitingPayment` |
| Câu hỏi | Câu hỏi của domain expert | `IsReadyForFulfillment` |
| Lỗi | Câu phát biểu **luật** bị vi phạm | "A paid order cannot be cancelled; it must be refunded." |
| Test | **Câu nghiệp vụ** | `A_paid_order_cannot_be_cancelled_it_must_be_refunded` |

### Một ngôn ngữ chỉ đúng **trong một context**

"Đơn hàng" của Ordering (có dòng hàng, tổng tiền, trạng thái thanh toán) khác "đơn soạn hàng" của Kho (có vị trí kệ,
thùng hàng). Cố ép **một** định nghĩa cho cả công ty sẽ thất bại — Fowler gọi các từ kiểu này là **polyseme** (ví dụ kinh
điển: "Customer", "Product"). Lời giải không phải là cãi nhau cho ra một nghĩa, mà là **vẽ ranh giới**: trong Ordering,
"Order" nghĩa là A; trong Fulfillment, "PickingOrder" nghĩa là B. Đó là **Bounded Context** — chủ đề Lab 03. Glossary
của lab này vì thế ghi rõ **phạm vi: Ordering**.

### Phỏng vấn domain expert thế nào

- Hỏi **ví dụ cụ thể**, không hỏi định nghĩa trừu tượng: "Kể lần gần nhất đơn bị huỷ sau khi đã đóng gói?"
- Bắt các **cặp từ đồng nghĩa / một từ hai nghĩa**: "confirmed", "deleted vs cancelled".
- Hỏi **"rồi sao nữa?"** để lần ra trạng thái tiếp theo và ngoại lệ ("trả thiếu thì sao?").
- Biến **mã lỗi** thành **luật**: `ERR_02` → "số tiền nhận phải khớp tổng đơn".
- Ghi glossary **ngay trong buổi**, đọc lại cho họ nghe.

## 🛠️ Giải quyết

Code: [`start/`](start) · đáp án: [`solution/`](solution).

```powershell
cd labs/01-ubiquitous-language/start
dotnet test   # 3 test trong UbiquitousLanguageTests đang đỏ
```

### Bước 1 — Xây glossary

Đọc `docs/interview-notes.md`, trả lời 4 câu hỏi cuối file, điền `docs/glossary-ordering.md`. Mỗi thuật ngữ: tên dùng
trong code, nghĩa, ví dụ, **từ không được dùng**, người nắm nghĩa. Đáp án: [`solution/docs/glossary-ordering.md`](solution/docs/glossary-ordering.md).

### Bước 2 — Viết lại model theo glossary

Tạo trong `src/ShopFlow.Ordering`:

```csharp
public enum OrderStatus { Draft, AwaitingPayment, Paid, Cancelled }   // không có "Confirmed", không có "Deleted"

public sealed record OrderLine(string Sku, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => Quantity * UnitPrice;
}

public sealed class Order
{
    public static Order StartCheckout(string customerEmail) => new(customerEmail);

    public void Place()
    {
        if (Status != OrderStatus.Draft)
            throw new OrderingRuleViolation("Only a draft order can be placed.");
        if (_lines.Count == 0)
            throw new OrderingRuleViolation("An order needs at least one line to be placed.");
        Status = OrderStatus.AwaitingPayment;
    }

    public void ConfirmPayment(decimal amountReceived) { /* AwaitingPayment → Paid, amount must match */ }
    public void Cancel() { /* not allowed once Paid: "it must be refunded" */ }
    public bool IsReadyForFulfillment => Status == OrderStatus.Paid;
    // ...
}
```

Xem bản đầy đủ ở [`solution/src/ShopFlow.Ordering/Order.cs`](solution/src/ShopFlow.Ordering/Order.cs). Lưu ý: đây là
phiên bản **tập trung vào ngôn ngữ**; Lab 06–08 sẽ thêm Value Object (`Money`, `Sku`), Entity identity và biến `Order`
thành Aggregate thật.

### Bước 3 — Test đọc như câu nghiệp vụ

Xoá `OrderManager.cs` + `LegacyOrderManagerTests.cs`, viết `OrderTests.cs`:

```csharp
[Fact]
public void The_warehouse_may_pick_a_paid_order_but_not_one_awaiting_payment()
{
    var awaiting = PlacedWithAirPods();
    var paid = PlacedWithAirPods();
    paid.ConfirmPayment(5_000_000m);

    awaiting.IsReadyForFulfillment.ShouldBeFalse();
    paid.IsReadyForFulfillment.ShouldBeTrue();
}
```

Thử đọc danh sách tên test cho Linh nghe — nếu chị gật đầu được từng câu, bạn đã làm đúng.

### Bước 4 — "Language lint"

`UbiquitousLanguageTests` dùng reflection quét **tên public** của assembly: cấm các từ kỹ thuật (`Process`, `Handle`,
`Data`, `Manager`, `Flag`, `Amt`…), cấm từ mơ hồ `Confirmed`, yêu cầu có `OrderStatus` với đúng 4 trạng thái và `Order`
có các động từ `AddLine`, `Place`, `ConfirmPayment`, `Cancel`. Đây là cách **biến glossary thành thứ máy kiểm tra được**.

```powershell
cd labs/01-ubiquitous-language/solution
dotnet test   # 13 test xanh
```

## 💥 Break & Fix

1. Một dev "dọn code" đổi `Order.Place()` thành `Order.ProcessOrder()` và `ConfirmPayment` thành `HandlePayment`
   ("cho thống nhất với các service khác").
2. `dotnet test` → `Public_names_use_business_words_not_technical_jargon` **đỏ**, liệt kê `ProcessOrder`, `HandlePayment`;
   `Order_exposes_the_verbs_domain_experts_use` cũng đỏ.
3. Review cùng Linh: "Handle payment là xử lý gì? Nhận tiền? Hoàn tiền? Từ chối?" → domain expert không đọc được.
4. **Fix:** đổi lại tên theo glossary. Nếu thật sự cần một khái niệm mới (ví dụ "hoàn tiền một phần") → **thêm vào glossary
   trước**, rồi mới thêm vào code.

**Bài học:** tên trong code là **hợp đồng ngôn ngữ** với domain expert. Đổi tên không có trong glossary là phá hợp đồng.

## 🔭 Quan sát

- Chạy `dotnet test --list-tests` (hoặc xem Test Explorer) ở `solution/`: danh sách test là **bản đặc tả** viết bằng
  tiếng nghiệp vụ.
- So sánh message lỗi: `ERR_02` (start) vs "The amount received (4.000.000) must match the order total (5.000.000)."
  (solution) — cái nào support có thể trả lời khách?
- Trong solution, tìm `grep -rn "Confirmed" src/` → chỉ còn trong comment giải thích vì sao **cấm** dùng.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh (sau khi bạn làm) — gồm 4 test ngôn ngữ + ≥ 7 test nghiệp vụ của bạn.
- [ ] Glossary có ≥ 10 thuật ngữ, mỗi thuật ngữ có cột "Không dùng".
- [ ] Không còn số trạng thái hay mã lỗi trong code.
- [ ] Giải thích được vì sao **không** có trạng thái `Confirmed`.

## 🎤 Góc phỏng vấn

<details><summary>1. Ubiquitous Language là gì? Khác glossary thông thường ở đâu?</summary>

Ngôn ngữ chung, chặt chẽ giữa dev và domain expert, dựa trên domain model và được dùng ở mọi nơi — kể cả trong code.
Glossary chỉ là nơi ghi lại; điểm khác là UL **sống trong code** (tên class/method/test) và tiến hoá cùng model. Glossary
mà code không dùng thì chỉ là tài liệu chết.
</details>

<details><summary>2. Làm sao biết code đang "nói" đúng ngôn ngữ?</summary>

Đọc to tên method/test cho domain expert nghe; review code có domain expert (với test name); tránh từ kỹ thuật (Manager,
Process, Data); có thể tự động hoá bằng test reflection hoặc analyzer cấm từ. Dấu hiệu sai: phải "dịch" khi nói chuyện
với nghiệp vụ.
</details>

<details><summary>3. Hai phòng ban dùng cùng một từ với nghĩa khác nhau — xử lý thế nào?</summary>

Không ép một nghĩa chung cho cả công ty. Hoặc dùng hai từ khác nhau trong cùng context (Placed vs Paid thay cho
"confirmed"), hoặc nếu hai nghĩa thuộc hai mô hình khác nhau thì tách thành hai Bounded Context, mỗi context có UL riêng.
</details>

<details><summary>4. Có nên dịch tên class sang tiếng Việt cho khớp ngôn ngữ nghiệp vụ không?</summary>

Tuỳ team, nhưng phải nhất quán và một nghĩa. Phổ biến ở VN: code tiếng Anh, glossary hai cột (tiếng Anh trong code ↔
tiếng Việt nghiệp vụ dùng hằng ngày) để không phải dịch tuỳ hứng. Điều quan trọng là **ánh xạ 1–1** được ghi lại.
</details>

**Mẫu STAR:**
> **S:** Kho đóng gói đơn chưa thanh toán vì "confirmed" có hai nghĩa giữa Sales và Kho. **T:** Thống nhất ngôn ngữ và
> đưa nó vào code. **A:** Tổ chức buổi làm glossary với PO, kho, kế toán; cấm từ "confirmed"; đổi `Status` số thành enum
> có tên; method theo động từ nghiệp vụ; viết test đọc như câu nghiệp vụ và test reflection cấm từ kỹ thuật. **R:** Hết
> nhầm trạng thái; support đọc được message lỗi; PO review được danh sách test như đặc tả.

## 📚 Đọc thêm

- ⭐ [Ubiquitous Language — Martin Fowler](https://martinfowler.com/bliki/UbiquitousLanguage.html) — định nghĩa ngắn và đoạn trích Evans về trách nhiệm của dev và domain expert.
- ⭐ [Bounded Context — Martin Fowler](https://martinfowler.com/bliki/BoundedContext.html) — vì sao một ngôn ngữ chỉ đúng trong một context; ví dụ "meter" của công ty điện.
- [DDD Part 1: Strategic DDD — Vaadin](https://vaadin.com/blog/ddd-part-1-strategic-domain-driven-design) — mục *The Ubiquitous Language* (đọc trước cho Lab 03).
- [DDD Reference — Eric Evans](https://www.domainlanguage.com/ddd/reference/) — pattern *Ubiquitous Language* trong bản tóm tắt chính thức.

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| Glossary viết xong để trong Confluence, code vẫn `ProcessData` | Coi UL là tài liệu | Đổi tên trong code + test ngôn ngữ |
| Cố định nghĩa "Order" cho toàn công ty | Bỏ qua context | Ghi rõ phạm vi glossary; tách context ở Lab 03 |
| Đặt `OrderStatus.Confirmed` "cho quen" | Giữ từ mơ hồ | Dùng từ chính xác: `AwaitingPayment`, `Paid` |
| Test đặt tên `Test1`, `Place_ShouldWork` | Ngôn ngữ dev | Tên test = câu nghiệp vụ có điều kiện và kết quả |
| `UbiquitousLanguageTests` đỏ vì tên tham số `qty` | Lint quét cả tên tham số | Đổi thành `quantity` |
| "UL = tiếng Anh chuẩn" | Hiểu sai | UL là ngôn ngữ **của domain**, có thể pha tiếng Việt trong hội thoại, nhưng ánh xạ phải nhất quán |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
