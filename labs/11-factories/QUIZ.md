# Lab 11 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Factory trong DDD có mục đích chính là gì?
A) Tăng tốc độ tạo object
B) Đóng gói logic tạo phức tạp, trả về aggregate hợp lệ ngay khi tạo, đặt tên theo UL
C) Thay thế repository
D) Tạo bảng database

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Tạo aggregate là nghiệp vụ*.
</details>

**A2.** Lỗ hổng bảo mật trong ticket SF-1107 là gì?
A) Mật khẩu lưu dạng text
B) Thiếu HTTPS
C) API checkout nhận giá do client gửi lên
D) SQL injection

<details><summary>Đáp án</summary>

**C.** 📖 🎫; 🎤 câu 5.
</details>

**A3.** `Cart.Checkout(...)` thuộc dạng factory nào?
A) Factory method trên một aggregate để tạo aggregate khác
B) Abstract Factory
C) Reconstitution
D) Singleton

<details><summary>Đáp án</summary>

**A.** 📖 🔍 bảng *Dạng factory*.
</details>

**A4.** Vì sao `Cart.Checkout` không xoá giỏ hàng?
A) Vì quên
B) Vì Cart không có method Clear
C) Vì xoá giỏ chậm
D) Xoá giỏ là sửa aggregate thứ hai trong cùng transaction; Lab 12 xoá khi nhận event `OrderPlaced`

<details><summary>Đáp án</summary>

**D.** 📖 🔍 *Cart.Checkout*; test `Checking_out_does_not_empty_the_cart_in_the_same_transaction`.
</details>

**A5.** Giỏ 21 sản phẩm checkout thì sao?
A) Ném `DomainException` — factory gọi `Order.AddLine` nên invariant tối đa 20 dòng của Order vẫn được kiểm
B) Tạo đơn 21 dòng
C) Tạo hai đơn
D) Bỏ qua sản phẩm thứ 21

<details><summary>Đáp án</summary>

**A.** 📖 🔍 *Cart.Checkout*; 🔭.
</details>

**A6.** `Customer.Reconstitute` khác `Customer.Register` thế nào?
A) Giống hệt nhau
B) `Reconstitute` sinh Id mới
C) `Reconstitute` dựng lại khách đã tồn tại với Id đã lưu, không áp luật tạo mới
D) `Register` dùng cho database

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *Tạo mới vs dựng lại*.
</details>

**A7.** Sản phẩm không còn trong bảng giá khi checkout thì sao?
A) Lấy giá 0
B) `PriceList.PriceOf` ném `DomainException` "no longer sold" và checkout dừng
C) Lấy giá cũ trong giỏ
D) Bỏ qua sản phẩm

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 1*; test `A_product_that_is_no_longer_sold_stops_the_checkout`.
</details>

**A8.** Vì sao `CartItem` (Lab 09) không có giá và giá được lấy lúc checkout?
A) Để giá đúng thời điểm mua và không tin giá cũ/giá từ client
B) Để tiết kiệm bộ nhớ
C) Vì Money không lưu được
D) Vì yêu cầu của EF Core

<details><summary>Đáp án</summary>

**A.** Test `Checkout_prices_the_order_from_the_catalog_not_from_the_client`. 📖 🔭.
</details>

**A9.** `OrderBuilder` khác việc gán field bằng reflection thế nào?
A) Nhanh hơn
B) Không khác
C) Builder đi qua method domain thật nên không thể dựng order mà domain từ chối
D) Builder dùng database

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *Builder cho test*; test `The_builder_cannot_build_what_the_domain_refuses`.
</details>

**A10.** Test `An_aggregate_has_no_public_constructor` quét những aggregate nào?
A) Chỉ Order
B) Order, Cart, Customer
C) Mọi class trong Domain
D) Chỉ value object

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 2*.
</details>

**A11.** Trong Break & Fix, `public Order()` + `Status { get; set; }` cho phép tạo ra thứ gì?
A) Đơn hợp lệ
B) Không tạo được gì
C) Đơn Draft
D) Đơn "đã thanh toán" không có dòng hàng, không có khách

<details><summary>Đáp án</summary>

**D.** 📖 💥 bước 3.
</details>

**A12.** Vì sao `Cart.Checkout` nhận `PriceList` thay vì tự gọi `ICatalogPrices`?
A) Giữ factory pure: application lấy giá qua port (I/O ở rìa) rồi truyền vào
B) Vì interface không dùng được trong Domain
C) Vì PriceList nhanh hơn
D) Vì Cart không có constructor

<details><summary>Đáp án</summary>

**A.** 📖 🔍 *Cart.Checkout*.
</details>

**A13.** Khi nào nên tách một Factory class riêng thay vì static factory method?
A) Luôn luôn
B) Không bao giờ
C) Khi cần nhiều nguồn dữ liệu và logic tạo dài, làm aggregate phình
D) Khi dùng record

<details><summary>Đáp án</summary>

**C.** 📖 🔍 bảng *Dạng factory*; 🧯.
</details>

**A14.** Tại sao `Reconstitute` không nên gửi mail chào mừng?
A) Vì mail chậm
B) Vì khách đó đã tồn tại — dựng lại từ storage không phải sự kiện "đăng ký mới"
C) Vì không có SMTP
D) Vì Reconstitute là private

<details><summary>Đáp án</summary>

**B.** 📖 🧯.
</details>

**A15.** `PlaceOrderCommand` (nhận `UnitPrice`) còn được dùng cho mục đích nào trong lab?
A) Back-office tạo đơn thủ công; storefront dùng `CheckoutCartCommand`
B) Storefront
C) Mobile app
D) Không dùng nữa

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 4*.
</details>

**A16.** "Constructor 12 tham số" dễ gây lỗi gì?
A) Không biên dịch được
B) Chạy chậm
C) Tốn bộ nhớ
D) Truyền nhầm thứ tự các tham số cùng kiểu (ví dụ `discount` với `shipping`)

<details><summary>Đáp án</summary>

**D.** 📖 🎫.
</details>

**A17.** EF Core dựng lại entity đã lưu (reconstitution) có cần constructor public không?
A) Không — EF Core dùng được constructor private (Lab 16)
B) Có, bắt buộc
C) Chỉ với SQLite
D) Chỉ khi dùng record

<details><summary>Đáp án</summary>

**A.** 📖 🔍 bảng *Dạng factory*; 🧯.
</details>

**A18.** `OrderBuilder.AnOrder().Paid().Build()` không khai báo dòng nào. Kết quả?
A) Ném exception vì không có dòng
B) Đơn Paid với một dòng mặc định hợp lệ
C) Đơn Draft
D) `null`

<details><summary>Đáp án</summary>

**B.** Mặc định hợp lý. 📖 test `The_builder_only_states_what_matters_the_rest_has_sensible_defaults`.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Factory Method còn được gọi là gì (refactoring.guru)?
A) Virtual Constructor
B) Static Builder
C) Object Pool
D) Service Locator

<details><summary>Đáp án</summary>

**A.** 📖 [Factory Method](https://refactoring.guru/design-patterns/factory-method).
</details>

**B2.** Ví dụ "vấn đề" của Factory Method trên refactoring.guru là gì?
A) Ứng dụng ngân hàng
B) Ứng dụng logistics gắn chặt với `Truck`, muốn thêm `Ship`
C) Trò chơi điện tử
D) Ứng dụng chat

<details><summary>Đáp án</summary>

**B.** 📖 [Factory Method](https://refactoring.guru/design-patterns/factory-method) — *Problem*.
</details>

**B3.** Theo refactoring.guru, factory method có thể trả về object có sẵn không?
A) Không bao giờ
B) Chỉ trả null
C) Có — ví dụ từ cache hoặc object pool
D) Chỉ khi dùng Singleton

<details><summary>Đáp án</summary>

**C.** Tạo product không phải trách nhiệm chính của creator. 📖 [Factory Method](https://refactoring.guru/design-patterns/factory-method) — *Structure*.
</details>

**B4.** Nhược điểm được nêu của Factory Method là gì?
A) Không tuân theo Open/Closed
B) Gây coupling chặt
C) Không test được
D) Code có thể phức tạp hơn vì cần nhiều subclass mới

<details><summary>Đáp án</summary>

**D.** Ưu điểm: tránh coupling chặt, SRP, OCP. 📖 [Factory Method](https://refactoring.guru/design-patterns/factory-method) — *Pros and Cons*.
</details>

**B5.** Theo refactoring.guru, Factory Method là trường hợp đặc biệt của pattern nào?
A) Template Method
B) Observer
C) Strategy
D) Decorator

<details><summary>Đáp án</summary>

**A.** 📖 [Factory Method](https://refactoring.guru/design-patterns/factory-method) — *Relations with Other Patterns*.
</details>

**B6.** Factory Method phù hợp khi nào (refactoring.guru)?
A) Khi chỉ có một kiểu object duy nhất mãi mãi
B) Khi không biết trước chính xác kiểu object cần tạo, hoặc muốn tái sử dụng object thay vì tạo lại
C) Khi không có kế thừa
D) Khi dùng database

<details><summary>Đáp án</summary>

**B.** 📖 [Factory Method](https://refactoring.guru/design-patterns/factory-method) — *Applicability*.
</details>

**B7.** Intent của Builder là gì?
A) Đảm bảo chỉ có một instance
B) Sao chép object
C) Xây dựng object phức tạp từng bước
D) Theo dõi thay đổi

<details><summary>Đáp án</summary>

**C.** Cùng code xây dựng có thể tạo nhiều biểu diễn khác nhau. 📖 [Builder](https://refactoring.guru/design-patterns/builder) — *Intent*.
</details>

**B8.** Builder giải quyết vấn đề constructor nào?
A) Telescoping constructor — constructor khổng lồ nhiều tham số, đa số không dùng
B) Private constructor
C) Static constructor
D) Copy constructor

<details><summary>Đáp án</summary>

**A.** 📖 [Builder](https://refactoring.guru/design-patterns/builder) — *Problem*; *Applicability*.
</details>

**B9.** Vai trò của Director trong Builder là gì, và nó có bắt buộc không?
A) Lưu product vào database; bắt buộc
B) Tạo builder; bắt buộc
C) Thay thế builder; bắt buộc
D) Định nghĩa thứ tự các bước xây dựng; không bắt buộc

<details><summary>Đáp án</summary>

**D.** 📖 [Builder](https://refactoring.guru/design-patterns/builder) — *Director*.
</details>

**B10.** Trong Builder, vì sao product thường được lấy từ builder chứ không từ director?
A) Vì director không tồn tại
B) Vì các concrete builder có thể tạo product không có interface chung
C) Vì builder nhanh hơn
D) Vì director là static

<details><summary>Đáp án</summary>

**B.** 📖 [Builder](https://refactoring.guru/design-patterns/builder) — *Structure*.
</details>

**B11.** Builder có cho object khác truy cập product khi đang xây dựng không?
A) Có, luôn luôn
B) Chỉ director được
C) Không
D) Chỉ khi product là record

<details><summary>Đáp án</summary>

**C.** 📖 [Builder](https://refactoring.guru/design-patterns/builder) — *Solution*.
</details>

**B12.** Khác biệt giữa Abstract Factory và Builder theo refactoring.guru?
A) Abstract Factory trả product ngay; Builder cho chạy thêm các bước trước khi lấy product
B) Hai pattern giống hệt nhau
C) Builder trả product ngay; Abstract Factory cho chạy thêm bước
D) Abstract Factory chỉ dùng cho test

<details><summary>Đáp án</summary>

**A.** 📖 [Builder](https://refactoring.guru/design-patterns/builder) — *Relations with Other Patterns*.
</details>
