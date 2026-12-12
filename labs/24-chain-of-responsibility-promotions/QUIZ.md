# Lab 24 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Vì sao thứ tự áp giảm giá là **luật nghiệp vụ** chứ không phải chi tiết cài đặt?
A) Vì code chạy nhanh hơn
B) Vì đổi thứ tự sẽ đổi số tiền khách trả (330.500 thành 320.500 trong ví dụ), và kế toán phải đối soát với hoá đơn
C) Vì EF Core yêu cầu
D) Vì Marketing thích

<details><summary>Đáp án</summary>

**B.** 📖 🔍 "Thứ tự là luật nghiệp vụ".
</details>

**A2.** Gold 5% rồi coupon 10% trên đơn 1.000.000 đ (không có khuyến mãi) thì giảm bao nhiêu?
A) 150.000
B) 145.000 (50.000 + 10% của 950.000)
C) 100.000
D) 50.000

<details><summary>Đáp án</summary>

**B.** Mỗi mức % tính trên **phần còn lại**. 📖 `Discounts_stack_each_percentage_on_what_is_left`.
</details>

**A3.** Trong Chain of Responsibility của lab, **ai** quyết định có chạy bước tiếp theo?
A) `PricingService`
B) Chính mỗi handler: gọi `Next(...)` hoặc không
C) Một vòng `foreach`
D) Priority

<details><summary>Đáp án</summary>

**B.** 📖 🔍 bảng ba cách, 🛠️ Bước 3.
</details>

**A4.** Handler nào có thể **dừng** chuỗi, và dừng thế nào?
A) `DiscountCap`, bằng exception
B) `CouponRules`: trả `Result` lỗi (hết hạn, chưa đủ tối thiểu, `coupon.same_kind`) mà không gọi `Next`
C) `MemberDiscount`
D) Không handler nào

<details><summary>Đáp án</summary>

**B.** 📖 `A_refusal_stops_the_chain_nothing_after_it_runs`.
</details>

**A5.** Vì sao `CouponRules` đứng **đầu** chuỗi?
A) Cho đẹp
B) Để coupon không hợp lệ từ chối cả đơn **trước** khi tính bất kỳ khoản giảm nào
C) Vì nó nhanh nhất
D) Vì EF

<details><summary>Đáp án</summary>

**B.** 📖 comment của `CouponRules`.
</details>

**A6.** Vì sao `DiscountCap` đứng **cuối**?
A) Ngẫu nhiên
B) Trần phải thấy **mọi** khoản giảm thì mới cắt đúng 50% tổng
C) Vì nó trả lỗi
D) Vì nó dùng `Remaining`

<details><summary>Đáp án</summary>

**B.** 📖 🎤 câu 5.
</details>

**A7.** Một đơn bị chạm trần 50%. `DiscountState` ghi gì?
A) Sửa từng dòng giảm cho đủ 50%
B) `Discount` = mức trần, `CappedFrom` = tổng trước khi cắt, `Applied` giữ nguyên từng dòng; lý do kết thúc bằng ", capped at 50%"
C) Xoá dòng cuối
D) Báo lỗi

<details><summary>Đáp án</summary>

**B.** 📖 `The_cap_remembers_what_it_cut`.
</details>

**A8.** Một đơn có hai coupon %. Kết quả là gì?
A) Lấy coupon lớn hơn
B) Lỗi `coupon.same_kind`: mỗi đơn tối đa một coupon mỗi loại
C) Cộng cả hai
D) Bỏ qua cả hai

<details><summary>Đáp án</summary>

**B.** 📖 🎫 và bảng contract.
</details>

**A9.** Coupon `GIAM50K` (trừ 50.000 đ, không có mức tối thiểu) dùng cho đơn 40.000 đ. Giảm bao nhiêu?
A) 50.000
B) 40.000
C) 20.000: coupon chỉ được tối đa phần còn lại (40.000), rồi trần 50% cắt còn 20.000
D) 0

<details><summary>Đáp án</summary>

**C.** 📖 dòng "amount larger than the goods".
</details>

**A10.** Vì sao `DiscountState` là record **bất biến**?
A) Cho nhanh
B) Mỗi bước trả state mới, nên không handler nào sửa được quyết định của bước trước, và test xem được state sau từng bước
C) Vì EF yêu cầu
D) Vì record bắt buộc bất biến

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 2.
</details>

**A11.** Bẫy riêng của Chain of Responsibility mà Pipeline không có là gì?
A) Không dừng được
B) Một handler quên gọi `Next` sẽ âm thầm bỏ qua mọi bước sau nó
C) Không test được
D) Chậm

<details><summary>Đáp án</summary>

**B.** 📖 ⚖️ và 🧯.
</details>

**A12.** Trong rules engine tự viết của lab, thứ tự chạy nằm ở đâu?
A) Thứ tự khai báo
B) Các con số `Priority` (engine sắp xếp), cộng với cờ `StopAfter`
C) Tên rule
D) Ngẫu nhiên

<details><summary>Đáp án</summary>

**B.** Danh sách được cố ý khai báo lộn xộn. 📖 `RulesEngineCalculator`.
</details>

**A13.** Break & Fix 1 đổi chỗ coupon % và coupon trừ tiền trong `DiscountChain.Standard`. Điều gì xảy ra?
A) Không test nào đỏ
B) Contract test `chain` đỏ (330,500 thành 320,500), thêm test thứ tự chuỗi và test checkout; `pipeline` và `rules` vẫn xanh
C) Lỗi compile
D) Chỉ test integration đỏ

<details><summary>Đáp án</summary>

**B.** 📖 💥 kịch bản 1.
</details>

**A14.** Vì sao chạy **cùng một bảng** cho chain, pipeline và rules engine lại có ích?
A) Để có nhiều test hơn
B) Bảng là luật nghiệp vụ. Thiết kế nào lệch sẽ đỏ đích danh, còn các thiết kế khác chứng minh luật vẫn đúng
C) Để chọn thiết kế nhanh nhất
D) Không có ích

<details><summary>Đáp án</summary>

**B.** 📖 ⚖️ và 💥.
</details>

**A15.** Field `couponCodes` được đưa vào API thế nào để **không** phá v1?
A) Đổi tên `couponCode` thành `couponCodes`
B) **Thêm** field optional bên cạnh `couponCode` và gộp cả hai trong command. Client cũ vẫn chạy
C) Tạo `/api/v2`
D) Bắt buộc gửi cả hai

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 4.
</details>

**A16.** Lab tìm ra lỗi gì ở tầng lưu trữ, và test nào bắt được?
A) Thiếu index
B) Cột `DiscountReason` `varchar(100)` quá ngắn cho lý do cộng dồn. Chỉ test integration PostgreSQL bắt được (`22001`)
C) Deadlock
D) Không có lỗi

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 5, 💥 kịch bản 3.
</details>

**A17.** Khi nào **Pipeline** là lựa chọn tốt hơn Chain of Responsibility?
A) Khi có bước cần tự dừng chuỗi
B) Khi **mọi** bước luôn chạy theo thứ tự cố định và không bước nào cần quyết định thay vòng lặp
C) Khi luật đến từ DB
D) Không bao giờ

<details><summary>Đáp án</summary>

**B.** 📖 ⚖️ "Khi nào chọn cách nào".
</details>

**A18.** Vì sao `PricingService` vẫn qua được convention test "domain service stateless" dù dùng một chuỗi handler?
A) Test bị tắt
B) Chuỗi là `static readonly`, được dựng một lần rồi không đổi. `PricingService` không có field
C) Vì handler là struct
D) Vì có DI

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 3.
</details>

## Phần B — Từ các link 📚

**B1.** Theo *Refactoring.Guru — Chain of Responsibility*, ý định (intent) của pattern là gì?
A) Bọc object để thêm hành vi
B) Chuyển request dọc theo một chuỗi handler. Mỗi handler quyết định xử lý hay chuyển tiếp
C) Thông báo cho nhiều subscriber
D) Tạo object phức tạp từng bước

<details><summary>Đáp án</summary>

**B.** 📖 [Chain of Responsibility](https://refactoring.guru/design-patterns/chain-of-responsibility).
</details>

**B2.** Theo Refactoring.Guru, vai trò nào thường giữ tham chiếu tới handler kế tiếp và có thể chuyển tiếp mặc định?
A) Client
B) Base Handler (tuỳ chọn)
C) Concrete Handler
D) Mediator

<details><summary>Đáp án</summary>

**B.** 📖 [Chain of Responsibility](https://refactoring.guru/design-patterns/chain-of-responsibility).
</details>

**B3.** Nhược điểm duy nhất trang này liệt kê cho CoR là gì?
A) Chậm
B) Một số request có thể không được xử lý (đi hết chuỗi mà không ai nhận)
C) Vi phạm Open/Closed
D) Khó đọc

<details><summary>Đáp án</summary>

**B.** 📖 [Chain of Responsibility](https://refactoring.guru/design-patterns/chain-of-responsibility).
</details>

**B4.** Theo Refactoring.Guru, CoR và Decorator khác nhau ở điểm nào?
A) Không khác gì
B) Cấu trúc tương tự, nhưng handler CoR được dừng chuỗi bất cứ lúc nào, còn decorator không được chặn luồng
C) Decorator chỉ có một method
D) CoR không dùng đệ quy

<details><summary>Đáp án</summary>

**B.** 📖 [Chain of Responsibility](https://refactoring.guru/design-patterns/chain-of-responsibility).
</details>

**B5.** Theo trang này, client có bắt buộc gửi request vào handler **đầu tiên** của chuỗi không?
A) Có, luôn luôn
B) Không: request có thể gửi tới bất kỳ handler nào trong chuỗi
C) Chỉ handler cuối
D) Chỉ qua Mediator

<details><summary>Đáp án</summary>

**B.** 📖 [Chain of Responsibility](https://refactoring.guru/design-patterns/chain-of-responsibility).
</details>

**B6.** Theo *ASP.NET Core Middleware*, middleware "short-circuit" (không gọi `next`) được gọi là gì?
A) Branch middleware
B) Terminal middleware: nó chặn các middleware sau xử lý request
C) Inline middleware
D) Endpoint

<details><summary>Đáp án</summary>

**B.** Static files là ví dụ. 📖 [ASP.NET Core Middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/).
</details>

**B7.** Theo trang Middleware, `Run` khác `Use` thế nào?
A) Không khác
B) `Run` không có tham số `next`. Delegate `Run` đầu tiên luôn kết thúc pipeline, mọi `Use`/`Run` sau nó không được gọi
C) `Run` chạy song song
D) `Use` chỉ dùng cho static files

<details><summary>Đáp án</summary>

**B.** 📖 [ASP.NET Core Middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/).
</details>

**B8.** Trang Middleware nói gì về **thứ tự** middleware?
A) Không quan trọng
B) Thứ tự khai báo quyết định thứ tự gọi (response đi theo chiều ngược lại), và nó quan trọng với bảo mật, hiệu năng, chức năng
C) Framework tự sắp xếp
D) Chỉ quan trọng với logging

<details><summary>Đáp án</summary>

**B.** Đúng như *Discount Order* của lab. 📖 [ASP.NET Core Middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/).
</details>

**B9.** Theo trang Middleware, `UseWhen` khác `MapWhen` ở điểm nào?
A) Không khác
B) Nhánh `UseWhen` nhập lại pipeline chính nếu không chứa terminal middleware, còn `MapWhen` thì không
C) `UseWhen` chỉ theo path
D) `MapWhen` chạy sau endpoint

<details><summary>Đáp án</summary>

**B.** 📖 [ASP.NET Core Middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/).
</details>

**B10.** Theo *Fowler — Rules Engine*, mô hình tính toán đằng sau phần lớn rules engine là gì?
A) Actor model
B) Production Rule System: tập luật, mỗi luật có điều kiện và hành động (giống một loạt if-then)
C) Event sourcing
D) Map-reduce

<details><summary>Đáp án</summary>

**B.** 📖 [Rules Engine](https://martinfowler.com/bliki/RulesEngine.html).
</details>

**B11.** Fowler đánh giá thế nào về lời hứa "người nghiệp vụ tự viết luật"?
A) Luôn thành công
B) Nghe hợp lý nhưng hiếm khi thành sự thật
C) Chỉ cần đào tạo
D) Không nhắc tới

<details><summary>Đáp án</summary>

**B.** 📖 [Rules Engine](https://martinfowler.com/bliki/RulesEngine.html).
</details>

**B12.** Fowler khuyên gì về **chaining** (luật này đổi trạng thái làm luật khác khớp)?
A) Dùng càng nhiều càng tốt
B) Rất cẩn thận: hạn chế hoặc bỏ hẳn, vì nó rất khó lý giải và debug
C) Bắt buộc phải có
D) Chỉ dùng trong test

<details><summary>Đáp án</summary>

**B.** Lab cũng không cho rule nào kích hoạt rule khác. 📖 [Rules Engine](https://martinfowler.com/bliki/RulesEngine.html).
</details>
