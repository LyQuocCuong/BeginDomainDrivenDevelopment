# Lab 06 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Đặc điểm nào **không** phải của Value Object?
A) Bất biến
B) So sánh theo giá trị
C) Có danh tính xuyên suốt vòng đời
D) Tự validate khi tạo

<details><summary>Đáp án</summary>

**C.** Danh tính là đặc điểm của Entity (Lab 07). 📖 🔍 *Value Object là gì*.
</details>

**A2.** "Primitive obsession" trong ticket gây ra lỗi nào?
A) Cộng giá USD vào đơn VND mà không ai cản
B) API chạy chậm
C) Không build được
D) Lỗi kết nối database

<details><summary>Đáp án</summary>

**A.** `decimal` không biết tiền tệ. 📖 🎫; 🔍 *Primitive obsession*.
</details>

**A3.** Vì sao `Money.Amount` là get-only mà không dùng `init`?
A) Vì `init` chạy chậm hơn
B) Vì `init` cho phép `money with { Amount = -5 }` tạo tiền âm mà không qua constructor
C) Vì EF Core không hỗ trợ `init`
D) Vì record không cho phép `init`

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 1*; 💥 bước 2.
</details>

**A4.** `Money.Vnd(10_000.6m)` có giá trị bằng bao nhiêu?
A) `10.000,6 VND`
B) `10.000 VND`
C) Ném `DomainException`
D) `10.001 VND`

<details><summary>Đáp án</summary>

**D.** VND có 0 chữ số lẻ, làm tròn `AwayFromZero` khi tạo. 📖 🔭; test `Dong_has_no_minor_unit...`.
</details>

**A5.** `Math.Round(2.5m)` (không truyền `MidpointRounding`) trả về gì?
A) 3
B) 2,5
C) 2
D) Ném exception

<details><summary>Đáp án</summary>

**C.** Mặc định là banker's rounding (`ToEven`). 📖 🛠️ *Bước 1* ghi chú; 🧯.
</details>

**A6.** `Money.Vnd(1m) + new Money(1m, Currency.Usd)` thì sao?
A) Ném `DomainException` — không cộng khác tiền tệ
B) Ra `2 VND`
C) Ra `2 USD`
D) Tự quy đổi theo tỷ giá

<details><summary>Đáp án</summary>

**A.** `EnsureSameCurrency`. 📖 🛠️ *Bước 1*; test `Money_in_different_currencies_cannot_be_added`.
</details>

**A7.** Bug "aliasing" là gì?
A) Hai class trùng tên
B) Nhiều chỗ giữ chung một object có thể sửa được; sửa ở một chỗ làm chỗ khác đổi theo
C) Đặt alias cho namespace
D) Hai biến cùng giá trị nhưng khác tham chiếu

<details><summary>Đáp án</summary>

**B.** Lý do chính khiến VO phải bất biến. 📖 🔍 *Vì sao phải bất biến*.
</details>

**A8.** `Address` dùng base class `ValueObject` thay vì `record` vì sao?
A) Vì record không hỗ trợ string
B) Vì Address có nhiều property
C) Vì base class nhanh hơn
D) Để tự chọn equality components: bỏ qua `Note`, so không phân biệt hoa-thường

<details><summary>Đáp án</summary>

**D.** 📖 🔍 bảng *record hay base class*; 🛠️ *Bước 3*.
</details>

**A9.** Vì sao `Quantity` là record **class** chứ không phải `readonly record struct`?
A) `default(Quantity)` của struct có `Value = 0` mà không chạy constructor → lọt validate
B) Struct không có equality
C) Struct không dùng được trong List
D) Struct không implement được interface

<details><summary>Đáp án</summary>

**A.** 📖 🔍 ghi chú cuối; test `A_value_object_is_a_class_so_default_cannot_skip_validation`.
</details>

**A10.** Một record chứa `List<string>` sẽ so sánh list đó thế nào?
A) So từng phần tử
B) Không so sánh list
C) So bằng tham chiếu của list
D) Lỗi biên dịch

<details><summary>Đáp án</summary>

**C.** Bẫy phổ biến. 📖 🔍 bảng *record hay base class*; 🧯.
</details>

**A11.** `Address.WithStreet(...)` minh hoạ khái niệm nào?
A) Side-effect-free function: trả object mới, không sửa object cũ
B) Lazy loading
C) Factory Method
D) Builder

<details><summary>Đáp án</summary>

**A.** 📖 🔍 bảng đặc điểm; test `Changing_the_street_returns_a_new_address...`.
</details>

**A12.** Khách thêm `ip16-128` rồi `IP16-128`. Sau Lab 06, đơn có mấy dòng?
A) 2 dòng
B) 1 dòng, quantity cộng dồn
C) Ném lỗi trùng SKU
D) 0 dòng

<details><summary>Đáp án</summary>

**B.** `Sku` chuẩn hoá chữ hoa nên hai giá trị bằng nhau. 📖 🛠️ *Bước 4*.
</details>

**A13.** Ở Lab 06, `PlaceOrderCommand` vẫn dùng `string`/`int`/`decimal`. Vì sao?
A) Quên refactor
B) Vì Application không được biết Domain
C) Vì JSON không có kiểu
D) Command là hình dạng của thế giới bên ngoài; handler chuyển sang VO ở biên

<details><summary>Đáp án</summary>

**D.** 📖 🛠️ *Bước 5*.
</details>

**A14.** Test nào bắt được Break & Fix (thêm `set` cho `Money.Amount`)?
A) `Domain_does_not_depend_on_frameworks`
B) `Money_cannot_be_negative`
C) `A_value_object_has_no_setters(Money)`
D) Không test nào

<details><summary>Đáp án</summary>

**C.** Convention test quét mọi kiểu trong `SharedKernel`. 📖 💥.
</details>

**A15.** Vì sao không nên tạo `Money` từ `double`?
A) `double` có sai số nhị phân (0.1 + 0.2 ≠ 0.3)
B) `double` không nhân được
C) `double` không âm được
D) C# không cho phép

<details><summary>Đáp án</summary>

**A.** 📖 🧯.
</details>

**A16.** Sau khi đã có VO always-valid, Application có nên validate lại email "cho chắc" không?
A) Có, validate càng nhiều càng tốt
B) Có, vì VO có thể sai
C) Chỉ khi chạy production
D) Không: VO đã đảm bảo hợp lệ; Application chỉ chuyển đổi primitive → VO

<details><summary>Đáp án</summary>

**D.** 📖 🧯 "Validate lại ở Application".
</details>

**A17.** `ReferenceEquals(new Sku("a-1"), new Sku("A-1"))` và `new Sku("a-1") == new Sku("A-1")` lần lượt là?
A) true, true
B) false, false
C) false, true
D) true, false

<details><summary>Đáp án</summary>

**C.** Hai object, một giá trị. 📖 🔭.
</details>

**A18.** `Address` trong đơn hàng là VO. Trong context nào nó có thể là Entity?
A) Không bao giờ
B) Hệ thống quản lý địa chỉ bưu cục cần theo dõi từng địa chỉ qua thời gian
C) Khi địa chỉ dài
D) Khi lưu vào database

<details><summary>Đáp án</summary>

**B.** VO hay Entity phụ thuộc Bounded Context. 📖 🎤 câu 1.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Fowler dùng ví dụ nào để minh hoạ bug aliasing?
A) Một `List` dùng chung
B) Một biến `Date` gán cho biến khác rồi gọi `setDate`
C) Một chuỗi `String`
D) Một số `int`

<details><summary>Đáp án</summary>

**B.** Gán ngày nghỉ hưu cho ngày tiệc rồi sửa → cả hai đổi. Kết luận: VO nên bất biến. 📖 [Value Object — Fowler](https://martinfowler.com/bliki/ValueObject.html).
</details>

**B2.** Theo Fowler, đâu là ví dụ điển hình của value object?
A) Customer, Order
B) Repository, Service
C) Point, Money, Range
D) Database, Controller

<details><summary>Đáp án</summary>

**C.** Ông cũng gợi ý thay `string` (ví dụ số điện thoại) bằng VO. 📖 [Value Object — Fowler](https://martinfowler.com/bliki/ValueObject.html).
</details>

**B3.** Theo Fowler, đối tượng so sánh bằng danh tính (identity) được gọi là gì?
A) Reference object
B) Data object
C) Transfer object
D) Static object

<details><summary>Đáp án</summary>

**A.** Entity là dạng phổ biến của reference object. 📖 [Value Object — Fowler](https://martinfowler.com/bliki/ValueObject.html).
</details>

**B4.** Bản cải tiến của Khorikov cho base class Value Object dựa trên method nào?
A) `EqualsCore` và `GetHashCodeCore`
B) `Validate()`
C) `Clone()`
D) `GetEqualityComponents()`

<details><summary>Đáp án</summary>

**D.** Bản đầu dùng `EqualsCore`/`GetHashCodeCore`; bản cải tiến chỉ cần liệt kê thành phần. 📖 [Value Object: a better implementation](https://enterprisecraftsmanship.com/posts/value-object-better-implementation/).
</details>

**B5.** Khorikov phản đối so sánh VO tự động bằng reflection vì sao?
A) Reflection bị cấm trong .NET
B) Không xử lý tốt collection và không loại trừ được field (ví dụ `Comment`)
C) Reflection không đọc được private field
D) Reflection không chạy trên Linux

<details><summary>Đáp án</summary>

**B.** 📖 [Value Object: a better implementation](https://enterprisecraftsmanship.com/posts/value-object-better-implementation/).
</details>

**B6.** Trong ví dụ `Money` của Khorikov, vì sao `new Money("usd", 2.2222m)` bằng `new Money("USD", 2.22m)`?
A) Equality components là `Currency.ToUpper()` và `Math.Round(Amount, 2)`
B) Vì so sánh bằng `ToString()`
C) Vì Money là struct
D) Vì so sánh bằng tham chiếu

<details><summary>Đáp án</summary>

**A.** 📖 [Value Object: a better implementation](https://enterprisecraftsmanship.com/posts/value-object-better-implementation/).
</details>

**B7.** Theo Microsoft, hai đặc điểm chính của value object là gì?
A) Có Id và mutable
B) Lưu ở bảng riêng và có khoá ngoại
C) Không identity và bất biến
D) Async và thread-safe

<details><summary>Đáp án</summary>

**C.** Bất biến còn cho phép tái sử dụng instance. 📖 [Implement value objects](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/implement-value-objects) — *Important characteristics*.
</details>

**B8.** Theo Microsoft, EF Core lưu value object `Address` của `Order` bằng cách nào?
A) `DbSet<Address>` riêng
B) Owned entity type: `OwnsOne(o => o.Address)`, cột mặc định `Address_Street`…
C) Lưu JSON vào một cột `string` duy nhất là cách bắt buộc
D) Không lưu được

<details><summary>Đáp án</summary>

**B.** Owned type không được phát hiện theo convention, phải khai báo. 📖 [Implement value objects](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/implement-value-objects) — *Persist value objects as owned entity types*.
</details>

**B9.** Trong ví dụ của Microsoft (không overload `==`), `one == two` với hai `Address` cùng giá trị trả về gì?
A) `true`
B) Ném exception
C) Không biên dịch
D) `false`, trong khi `Equals` trả `true`

<details><summary>Đáp án</summary>

**D.** Vì vậy base class ShopFlow overload cả `==` và `!=`. 📖 [Implement value objects](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/implement-value-objects) — *Value object comparison semantics*.
</details>

**B10.** Theo *Evans Classification*, ba loại domain object là gì?
A) Entity, Value Object, Service
B) Model, View, Controller
C) Aggregate, Repository, Factory
D) Command, Query, Event

<details><summary>Đáp án</summary>

**A.** 📖 [Evans Classification — Fowler](https://martinfowler.com/bliki/EvansClassification.html).
</details>

**B11.** Theo Fowler (*Evans Classification*), một điểm phân biệt rõ giữa value và entity là gì?
A) Value luôn lớn hơn entity
B) Value lưu trong cache
C) Value override equality (và hash), entity thường không
D) Entity không có method

<details><summary>Đáp án</summary>

**C.** 📖 [Evans Classification — Fowler](https://martinfowler.com/bliki/EvansClassification.html).
</details>

**B12.** Theo tài liệu C# về `record`, bất biến của record là loại gì?
A) Bất biến sâu — mọi thứ bên trong đều không đổi
B) Bất biến nông — nội dung một mảng bên trong vẫn sửa được
C) Không bất biến
D) Chỉ bất biến trong Release build

<details><summary>Đáp án</summary>

**B.** Tài liệu cũng nói record không phù hợp làm entity type của EF Core. 📖 [Records — C# reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record) — *Immutability*.
</details>
