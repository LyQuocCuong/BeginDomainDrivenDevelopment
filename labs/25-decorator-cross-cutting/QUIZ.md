# Lab 25 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Một Decorator trong lab có đặc điểm nào?
A) Kế thừa class adapter thật
B) Implement **cùng interface** với object nó bọc, giữ object đó bên trong, thêm việc trước/sau rồi gọi tiếp
C) Sửa code của handler
D) Thay đổi interface của port

<details><summary>Đáp án</summary>

**B.** 📖 🔍 "Port cho ta một chỗ để bọc".
</details>

**A2.** Ticket yêu cầu "không sửa domain, handler". Vì sao Decorator đáp ứng được?
A) Vì dùng reflection
B) Handler chỉ biết interface của port. DI đưa cho nó bản đã bọc, nên handler không đổi dòng nào
C) Vì Scrutor sửa IL
D) Không đáp ứng được

<details><summary>Đáp án</summary>

**B.** 📖 🔭 `Every_attempt_is_logged…` chạy qua handler hoàn tiền của Lab 16.
</details>

**A3.** Với `services.Decorate<IPaymentGateway, LoggingPaymentGateway>()` rồi `services.Decorate<IPaymentGateway, RetryingPaymentGateway>()`,
resolve `IPaymentGateway` được cấu trúc nào?
A) `Logging(Retrying(provider))`
B) `Retrying(Logging(provider))`: lệnh `Decorate` cuối là lớp ngoài cùng
C) Chỉ `Retrying`
D) Lỗi vì đăng ký hai lần

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 3.
</details>

**A4.** Vì sao lab muốn `Retrying(Logging(provider))` chứ không phải ngược lại?
A) Cho nhanh
B) Để **mỗi lần thử** được log. Vận hành thấy nhà cung cấp chập chờn kể cả khi lần cuối thành công
C) Để log ít hơn
D) Không có lý do

<details><summary>Đáp án</summary>

**B.** 📖 🎫 yêu cầu 3, 💥 kịch bản 3.
</details>

**A5.** `RetryingPaymentGateway` retry những lỗi nào?
A) Mọi exception
B) Chỉ `PaymentGatewayUnavailableException`: nhà cung cấp từ chối **trước khi làm gì**
C) Chỉ `TimeoutException`
D) Không retry gì

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 2.
</details>

**A6.** Vì sao **không** retry `TimeoutException` khi hoàn tiền?
A) Timeout không bao giờ xảy ra
B) Có thể tiền đã chuyển, chỉ câu trả lời bị mất. Gọi lại có thể hoàn tiền hai lần
C) Vì .NET cấm
D) Vì timeout là lỗi nghiệp vụ

<details><summary>Đáp án</summary>

**B.** 📖 💥 kịch bản 2: `Refunds.Count should be 1 but was 2`.
</details>

**A7.** Muốn retry an toàn cả timeout thì cần gì?
A) Retry nhiều lần hơn
B) **Idempotency key** mà nhà cung cấp hiểu (ví dụ `refund:{orderId}`). Đây là thay đổi hợp đồng của port
C) Một decorator log
D) Cache

<details><summary>Đáp án</summary>

**B.** 📖 💥 kịch bản 2 (Fix).
</details>

**A8.** Vì sao cache giá Catalog là chấp nhận được?
A) Giá không bao giờ đổi
B) Giá là reference data của context khác, hiếm đổi. Đơn giữ giá **lúc đặt**, và Pricing đã đồng ý trễ tối đa 1 phút
C) Vì cache luôn đúng
D) Vì Catalog chậm

<details><summary>Đáp án</summary>

**B.** 📖 🔍 bảng "Cache được ở đâu?".
</details>

**A9.** `CachedCatalogPrices` xử lý SKU **không bán** (không có giá) thế nào?
A) Cache "không bán" trong 60 giây
B) Không cache: sản phẩm mới đăng bán thì bán được ngay
C) Ném exception
D) Trả giá 0

<details><summary>Đáp án</summary>

**B.** 📖 `A_product_not_sold_is_not_cached_so_a_new_listing_sells_at_once`.
</details>

**A10.** Giỏ có `[APP-PRO2, CASE-01]`, cache đang giữ `APP-PRO2`. Decorator hỏi Catalog thế nào?
A) Hỏi cả hai
B) Hỏi **một lần**, chỉ `CASE-01`
C) Hỏi từng SKU một
D) Không hỏi

<details><summary>Đáp án</summary>

**B.** 📖 `Only_the_skus_not_cached_are_asked_for_in_one_call`.
</details>

**A11.** Vì sao test cache và retry không cần `Thread.Sleep`?
A) Test không kiểm thời gian
B) Decorator đọc giờ và chờ qua `TimeProvider`. Test dùng `FakeTimeProvider` để tua đồng hồ (hoặc `PaymentRetryOptions.Immediate`)
C) Dùng `Task.Yield`
D) Chạy song song

<details><summary>Đáp án</summary>

**B.** 📖 🔭.
</details>

**A12.** Break & Fix 1 cache `ICustomerRepository`. Điều gì xảy ra trên PostgreSQL?
A) Nhanh hơn, không lỗi gì
B) Request thanh toán nhận object từ cache mà DbContext của nó không theo dõi. `RecordPaidOrder` không được lưu, khách vẫn "mua lần đầu", mất điểm
C) Lỗi compile
D) Deadlock

<details><summary>Đáp án</summary>

**B.** 📖 💥 kịch bản 1: `stored.PaidOrders should be 1 but was 0`.
</details>

**A13.** Vì sao lỗi ở câu A12 **không** lộ ra ở các test in-memory?
A) Test in-memory bị tắt
B) Cache và repository in-memory trả về **cùng một object**, nên thay đổi vẫn "được lưu". Chỉ PostgreSQL thật mới lộ
C) In-memory không có Customer
D) Vì Scrutor không chạy in-memory

<details><summary>Đáp án</summary>

**B.** 📖 💥 kịch bản 1.
</details>

**A14.** Rào chắn nào bắt lỗi cache aggregate ngay ở tầng test nhanh?
A) Architecture test về namespace
B) `Repositories_of_aggregates_are_never_behind_a_cache`: resolve 3 repository ở cả hai chế độ và đòi đúng adapter gốc
C) Không có
D) Test API

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 4.
</details>

**A15.** Decorator logging gặp lỗi từ lớp trong. Nó phải làm gì?
A) Nuốt lỗi, trả về bình thường
B) Ghi log rồi `throw;`. Decorator thêm hành vi, không đổi kết quả
C) Retry
D) Đổi sang lỗi khác

<details><summary>Đáp án</summary>

**B.** 📖 `The_logging_decorator_records_the_failure_but_never_changes_the_outcome`.
</details>

**A16.** Một command sai (`CancelOrderCommand(Guid.Empty)`) gửi qua dispatcher. Decorator open generic `AuditingCommandHandler` có thấy nó không?
A) Có, decorator chạy trước validation
B) Không. `ValidationBehavior` (pipeline) nằm **ngoài** handler đã bọc và chặn lại trước
C) Có, vì Scrutor chạy trước dispatcher
D) Tuỳ lúc

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 5, `HandlerDecorationTests`.
</details>

**A17.** Việc nào nên dùng **decorator quanh port** thay vì pipeline behavior?
A) Validate command
B) Retry một lời gọi ra cổng thanh toán nằm **bên trong** handler, chỗ pipeline không nhìn thấy
C) Mở transaction cho use case
D) Log tên use case

<details><summary>Đáp án</summary>

**B.** 📖 ⚖️ "Khi nào chọn cách nào".
</details>

**A18.** Scrutor được tham chiếu ở project nào? Vì sao?
A) Domain, để entity tự bọc
B) Chỉ Infrastructure, nơi ghép adapter. Domain và Application không biết đến decorator
C) Api
D) Mọi project

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 3.
</details>

## Phần B — Từ các link 📚

**B1.** Theo *Refactoring.Guru — Decorator*, pattern này còn có tên gọi khác là gì?
A) Proxy
B) Wrapper
C) Handler
D) Facade

<details><summary>Đáp án</summary>

**B.** 📖 [Decorator](https://refactoring.guru/design-patterns/decorator).
</details>

**B2.** Theo Refactoring.Guru, vai trò **Base Decorator** làm gì?
A) Chứa luật nghiệp vụ
B) Giữ tham chiếu tới component được bọc và uỷ quyền mọi việc cho nó. Concrete Decorator thêm hành vi trước hoặc sau
C) Tạo component
D) Là client

<details><summary>Đáp án</summary>

**B.** 📖 [Decorator](https://refactoring.guru/design-patterns/decorator).
</details>

**B3.** Nhược điểm nào được Refactoring.Guru nêu cho Decorator?
A) Vi phạm Single Responsibility
B) Khó gỡ một lớp bọc cụ thể khỏi chồng, và khó làm hành vi không phụ thuộc thứ tự các lớp
C) Không thêm hành vi lúc runtime được
D) Bắt buộc dùng kế thừa

<details><summary>Đáp án</summary>

**B.** Đúng như bài học thứ tự `Decorate` của lab. 📖 [Decorator](https://refactoring.guru/design-patterns/decorator).
</details>

**B4.** Theo Refactoring.Guru, Decorator khác Adapter thế nào?
A) Giống hệt
B) Adapter **đổi** interface. Decorator giữ nguyên (hoặc mở rộng) interface và hỗ trợ ghép đệ quy
C) Decorator đổi interface
D) Adapter chỉ dùng cho UI

<details><summary>Đáp án</summary>

**B.** 📖 [Decorator](https://refactoring.guru/design-patterns/decorator).
</details>

**B5.** Theo Refactoring.Guru, Decorator khác Strategy ở chỗ nào?
A) Không khác
B) Decorator đổi "lớp vỏ" của object, còn Strategy đổi "ruột" (cách nó làm việc bên trong)
C) Strategy bọc object
D) Decorator chọn thuật toán

<details><summary>Đáp án</summary>

**B.** 📖 [Decorator](https://refactoring.guru/design-patterns/decorator).
</details>

**B6.** Theo README của *Scrutor*, thư viện thêm hai extension method nào cho `IServiceCollection`?
A) `AddDecorator` và `AddProxy`
B) `Scan` (quét assembly) và `Decorate` (bọc service đã đăng ký)
C) `Register` và `Resolve`
D) `Wrap` và `Unwrap`

<details><summary>Đáp án</summary>

**B.** 📖 [Scrutor](https://github.com/khellang/Scrutor).
</details>

**B7.** Trong ví dụ của README Scrutor, đăng ký `Decorated`, rồi `Decorate` bằng `Decorator`, rồi `Decorate` bằng `OtherDecorator`.
Resolve được gì?
A) `Decorator → OtherDecorator → Decorated`
B) `OtherDecorator → Decorator → Decorated`: lệnh bọc cuối là lớp ngoài cùng
C) Chỉ `Decorated`
D) Lỗi

<details><summary>Đáp án</summary>

**B.** 📖 [Scrutor](https://github.com/khellang/Scrutor).
</details>

**B8.** Theo *Retry pattern* (Azure Architecture Center), ba chiến lược xử lý lỗi là gì?
A) Log, ignore, crash
B) **Cancel** (lỗi không tạm thời), **Retry ngay** (lỗi hiếm như gói tin hỏng), **Retry sau một khoảng chờ** (lỗi kết nối, quá tải)
C) Cache, retry, fallback
D) Chỉ retry sau khoảng chờ

<details><summary>Đáp án</summary>

**B.** 📖 [Retry pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/retry).
</details>

**B9.** Theo Retry pattern, nên ghi log các lần thất bại đầu tiên ở mức nào?
A) Error, mọi lần
B) **Informational**. Chỉ lần cuối cùng thất bại mới ghi Error, để tránh báo động giả
C) Không log
D) Critical

<details><summary>Đáp án</summary>

**B.** Lab đang ghi Warning: một chỗ có thể cải tiến (🔭). 📖 [Retry pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/retry).
</details>

**B10.** Retry pattern khuyên gì khi một tác vụ có retry gọi một tác vụ khác **cũng** có retry?
A) Retry ở mọi tầng cho chắc
B) Tránh lồng: các tầng retry cộng dồn gây chờ rất lâu. Tầng dưới nên fail nhanh, tầng trên xử lý
C) Tăng số lần retry
D) Không nhắc tới

<details><summary>Đáp án</summary>

**B.** 📖 [Retry pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/retry).
</details>

**B11.** Theo *Cache-Aside pattern*, các bước khi đọc là gì?
A) Đọc DB, rồi ghi cache, rồi đọc cache
B) Đọc cache. Nếu trượt thì đọc data store, thêm vào cache rồi trả về
C) Chỉ đọc cache
D) Ghi cache trước khi đọc

<details><summary>Đáp án</summary>

**B.** Chính là `CachedCatalogPrices`. 📖 [Cache-Aside](https://learn.microsoft.com/en-us/azure/architecture/patterns/cache-aside).
</details>

**B12.** Cache-Aside nói gì về **cache cục bộ** (in-memory) khi chạy nhiều instance ứng dụng?
A) Luôn nhất quán
B) Mỗi instance có bản riêng nên dễ lệch nhau. Nên cho hết hạn sớm hơn, hoặc dùng cache dùng chung/phân tán
C) Không được dùng
D) Tự đồng bộ

<details><summary>Đáp án</summary>

**B.** 📖 [Cache-Aside](https://learn.microsoft.com/en-us/azure/architecture/patterns/cache-aside).
</details>
