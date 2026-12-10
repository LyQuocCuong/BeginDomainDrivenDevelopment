# Lab 10 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Vì sao luật tính giá được đặt vào domain service thay vì `Order`?
A) Vì Order đã quá nhiều code
B) Vì luật phụ thuộc Order, Customer (hạng) và Coupon — không đối tượng nào nên sở hữu luật về hai đối tượng kia
C) Vì domain service nhanh hơn
D) Vì EF Core yêu cầu

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Luật không thuộc về một entity nào*.
</details>

**A2.** Bug "giỏ hàng 4.250.000 đ, checkout 4.500.000 đ" bắt nguồn từ đâu?
A) Hai use case tự tính giá theo hai cách; một nơi cộng dồn giảm giá
B) Lỗi làm tròn
C) Database chậm
D) Coupon hết hạn

<details><summary>Đáp án</summary>

**A.** 📖 🎫; 💥 A.
</details>

**A3.** Khách Gold dùng coupon 10% cho đơn 5.000.000 đ được giảm bao nhiêu?
A) 750.000 đ (15%)
B) 250.000 đ (5%)
C) 500.000 đ (10%) — không cộng dồn, lấy ưu đãi tốt hơn
D) 0 đ

<details><summary>Đáp án</summary>

**C.** 📖 🎫; test `Discounts_do_not_stack...`.
</details>

**A4.** Đơn 520.000 đ của khách Gold có bị tính phí ship không?
A) Không, vì subtotal ≥ 500.000 đ
B) Không, vì khách Gold luôn miễn ship
C) Không xác định
D) Có — sau giảm 5% còn 494.000 đ, dưới ngưỡng miễn phí

<details><summary>Đáp án</summary>

**D.** Miễn phí ship xét **sau** giảm giá. 📖 🎫; test `Free_shipping_is_judged_after_the_discount`.
</details>

**A5.** Application service (`PlaceOrderHandler`) **không** nên làm việc nào?
A) Lấy customer, coupon từ repository
B) Quyết định khách Gold được giảm bao nhiêu
C) Gọi `order.Place(...)`
D) Lưu order

<details><summary>Đáp án</summary>

**B.** Đó là quyết định nghiệp vụ → domain service. 📖 🔍 bảng ba loại service.
</details>

**A6.** `UnpaidOrdersPolicy.EnsureCustomerMayPlaceAnother` nhận `int` thay vì `IOrderRepository` vì sao?
A) Vì int nhanh hơn
B) Vì không viết được interface
C) Giữ domain pure: application lấy số đếm (I/O ở rìa), domain chỉ quyết định
D) Vì repository chưa có

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *Domain model trilemma*.
</details>

**A7.** Ba thuộc tính của DDD trilemma là gì?
A) Completeness, purity, performance
B) Speed, cost, quality
C) Consistency, availability, partition tolerance
D) Encapsulation, inheritance, polymorphism

<details><summary>Đáp án</summary>

**A.** 📖 🔍 *Domain model trilemma*.
</details>

**A8.** Vì sao `Order.Place` nhận `PricingService` (double dispatch) thay vì nhận một `PriceQuote` tính sẵn từ ngoài?
A) Vì PriceQuote không serialize được
B) Order tự xin báo giá cho chính nó, ngay lúc đặt → không nhận nhầm báo giá của đơn khác hay báo giá cũ
C) Vì C# không cho truyền record
D) Để chạy nhanh hơn

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Truyền domain service vào aggregate*.
</details>

**A9.** Vì sao `PricingService` nhận tham số `today` thay vì gọi `DateTime.Now`?
A) Vì `DateTime.Now` không có trong .NET 10
B) Vì today luôn là cố định
C) Để giảm bộ nhớ
D) Đồng hồ là I/O ẩn; truyền vào giữ service pure và test được theo ngày bất kỳ

<details><summary>Đáp án</summary>

**D.** 📖 💥 B; 🧯.
</details>

**A10.** Sau khi đặt hàng có phí ship, khách phải trả số tiền nào khi `ConfirmPayment`?
A) `AmountDue` (tổng của báo giá)
B) `TotalAmount` (subtotal)
C) Bất kỳ số nào lớn hơn subtotal
D) Chỉ phí ship

<details><summary>Đáp án</summary>

**A.** Test `The_customer_must_pay_the_amount_due_not_the_subtotal`. 📖 🛠️ *Bước 1*.
</details>

**A11.** Domain service trong ShopFlow được đăng ký DI với lifetime nào và vì sao?
A) Scoped, vì giữ trạng thái theo request
B) Singleton, vì stateless
C) Transient, vì bắt buộc
D) Không đăng ký

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 4*.
</details>

**A12.** Test `DomainServiceConventionTests` kiểm tra hai điều gì?
A) Có interface và có async
B) Có tên kết thúc bằng Service
C) Không có field instance (stateless) và constructor không tham số (không với tới repository)
D) Được đăng ký singleton

<details><summary>Đáp án</summary>

**C.** 📖 💥 B.
</details>

**A13.** Dấu hiệu lạm dụng domain service là gì?
A) Có ít domain service
B) Domain service stateless
C) Domain service có tên theo UL
D) Luật của một entity bị kéo ra service, entity chỉ còn getter/setter (anemic)

<details><summary>Đáp án</summary>

**D.** 📖 🔍 ghi chú; 🎤 câu 2.
</details>

**A14.** Coupon `WELCOME10` hết hạn 2027-12-31. Dùng vào đúng ngày 2027-12-31 thì sao?
A) Bị từ chối
B) Vẫn hợp lệ
C) Giảm một nửa
D) Không xác định

<details><summary>Đáp án</summary>

**B.** `IsExpiredOn(day) => day > ValidUntil`. 📖 test `A_coupon_is_valid_on_its_last_day`.
</details>

**A15.** Trong ShopFlow, `InMemoryCouponRepository` là loại service nào?
A) Domain service
B) Application service
C) Infrastructure (adapter của port `ICouponRepository`)
D) Value object

<details><summary>Đáp án</summary>

**C.** 📖 🔍 bảng ba loại service.
</details>

**A16.** Hai checkout đồng thời có thể làm khách có 4 đơn chưa thanh toán. Thiết kế xử lý thế nào?
A) Chấp nhận và dùng corrective policy: huỷ đơn chưa thanh toán sau 24h
B) Khoá toàn bộ database
C) Đưa mọi đơn vào aggregate Customer
D) Không xử lý

<details><summary>Đáp án</summary>

**A.** 📖 🔍 *Domain model trilemma*; Lab 09 canvas.
</details>

**A17.** Vì sao test Application dùng `FakeTimeProvider`?
A) Vì `TimeProvider.System` không chạy trên Windows
B) Để chạy nhanh hơn
C) Vì xUnit yêu cầu
D) Để cố định "hôm nay", test coupon hết hạn/còn hạn không phụ thuộc ngày chạy

<details><summary>Đáp án</summary>

**D.** 📖 🛠️ *Bước 4*.
</details>

**A18.** Tên nào phù hợp nhất cho một domain service theo UL?
A) `OrderManager`
B) `PricingService.Quote`
C) `PriceHelper.Calc`
D) `Utils.Compute`

<details><summary>Đáp án</summary>

**B.** 📖 🧯 hàng đầu.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Theo Khorikov, khác biệt chính giữa domain service và application service là gì?
A) Domain service chứa domain logic, application service thì không
B) Domain service async, application service sync
C) Domain service có trạng thái
D) Application service nằm trong Domain

<details><summary>Đáp án</summary>

**A.** Cả hai đều stateless, làm việc trên entity và value object. 📖 [Domain services vs Application services](https://enterprisecraftsmanship.com/posts/domain-vs-application-services/).
</details>

**B2.** Theo Khorikov, application service đối với các quyết định nghiệp vụ thì sao?
A) Ra mọi quyết định
B) Điều phối các quyết định; domain service (cùng entity/VO) tham gia ra quyết định
C) Không liên quan
D) Lưu quyết định vào cache

<details><summary>Đáp án</summary>

**B.** 📖 [Domain services vs Application services](https://enterprisecraftsmanship.com/posts/domain-vs-application-services/).
</details>

**B3.** Theo Khorikov, khi nào **chắc chắn** cần tách domain service?
A) Khi có câu lệnh `if`
B) Khi code dài hơn 10 dòng
C) Khi vi phạm DRY hoặc application service trở nên quá phức tạp
D) Khi dùng async

<details><summary>Đáp án</summary>

**C.** Số dòng code hay sự có mặt của `if` không tự nó nói lên điều gì. 📖 [Domain services vs Application services](https://enterprisecraftsmanship.com/posts/domain-vs-application-services/) — *When to extract a domain service?*.
</details>

**B4.** Khorikov nói gì về việc inject domain service vào entity?
A) Domain service pure (isolated) thì dùng được từ entity/VO; impure thì không nên
B) Luôn cấm
C) Luôn khuyến khích
D) Chỉ dùng được với NHibernate

<details><summary>Đáp án</summary>

**A.** 📖 [Domain services vs Application services](https://enterprisecraftsmanship.com/posts/domain-vs-application-services/) — *Injecting a domain service into an entity*.
</details>

**B5.** Theo Khorikov (trilemma), domain model "pure" nghĩa là gì?
A) Không có bug
B) Không dùng inheritance
C) Chỉ có value object
D) Không với tới dependency ngoài process; chỉ phụ thuộc kiểu nguyên thuỷ hoặc class domain khác

<details><summary>Đáp án</summary>

**D.** 📖 [Domain model purity vs. completeness](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/) — *Domain model purity*.
</details>

**B6.** Thay repository bằng interface (hoặc delegate) có giữ được purity không, theo Khorikov?
A) Có, interface làm domain pure
B) Không — domain class vẫn với tới database qua đó
C) Chỉ với delegate
D) Chỉ khi dùng DI

<details><summary>Đáp án</summary>

**B.** 📖 [Domain model purity vs. completeness](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/) — *Domain model purity*.
</details>

**B7.** Lựa chọn "inject dependency ngoài process vào domain model" giữ được hai thuộc tính nào?
A) Purity và performance
B) Purity và completeness
C) Performance và completeness
D) Cả ba

<details><summary>Đáp án</summary>

**C.** Mất purity. 📖 [Domain model purity vs. completeness](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/) — *The trilemma*.
</details>

**B8.** Khorikov khuyến nghị đánh đổi nào?
A) Chọn domain model purity hơn completeness
B) Chọn completeness hơn purity
C) Luôn hy sinh performance
D) Không khuyến nghị gì

<details><summary>Đáp án</summary>

**A.** Trừ khi đẩy mọi đọc/ghi ra rìa mà không hại nhiều tới performance. 📖 [Domain model purity vs. completeness](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/) — *Which one is better?* / *Summary*.
</details>

**B9.** Theo Azure *Tactical DDD*, domain service thường đóng gói loại luật nào?
A) Luật hiển thị UI
B) Luật nghiệp vụ trải trên nhiều entity hoặc aggregate
C) Luật kết nối database
D) Luật phân quyền

<details><summary>Đáp án</summary>

**B.** Ví dụ `Scheduler` trong context giao hàng. 📖 [Using tactical DDD to design microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — *Domain and application services*.
</details>

**B10.** Theo Azure *Tactical DDD*, application service làm gì?
A) Chứa luật tính giá
B) Lưu trạng thái phiên
C) Điều phối use case: phối hợp domain service, repository, transaction, xác thực — không chứa business logic
D) Render UI

<details><summary>Đáp án</summary>

**C.** 📖 [Using tactical DDD to design microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — *Domain and application services*.
</details>

**B11.** Theo Azure *Tactical DDD*, một "service" trong DDD được định nghĩa thế nào?
A) Một object có trạng thái
B) Một microservice
C) Một REST endpoint
D) Một object stateless hiện thực logic không thuộc tự nhiên về entity hay value object

<details><summary>Đáp án</summary>

**D.** 📖 [Using tactical DDD to design microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — *Domain and application services*.
</details>

**B12.** Trong *Evans Classification*, Fowler nói gì về việc service phải stateless?
A) Luôn bắt buộc
B) Ông không còn cho rằng điều đó là cần thiết
C) Service phải có trạng thái
D) Service là entity

<details><summary>Đáp án</summary>

**B.** ShopFlow vẫn chọn stateless cho domain service vì dễ test và an toàn khi dùng chung. 📖 [Evans Classification](https://martinfowler.com/bliki/EvansClassification.html).
</details>
