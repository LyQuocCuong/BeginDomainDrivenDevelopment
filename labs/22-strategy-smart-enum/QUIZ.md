# Lab 22 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Vì sao `switch` trên `enum CustomerTier` nguy hiểm khi thêm Platinum?
A) Không compile
B) Nhánh `_ =>` âm thầm nuốt giá trị mới, nên Platinum bị đối xử như Regular mà trình biên dịch không báo
C) Chậm
D) Enum không lưu được

<details><summary>Đáp án</summary>

**B.** 📖 🔍.
</details>

**A2.** Nguyên tắc nào bị vi phạm khi mỗi hãng ship mới phải sửa 4 chỗ `switch`?
A) Liskov
B) Interface Segregation
C) Open/Closed
D) DRY trong test

<details><summary>Đáp án</summary>

**C.** 📖 🔍.
</details>

**A3.** Vì sao hạng thành viên dùng smart enum, còn hãng ship dùng Strategy?
A) Ngẫu nhiên
B) Smart enum nhanh hơn
C) Strategy không lưu được
D) Hạng là tập giá trị đóng mang dữ liệu và được lưu bằng tên. Hãng ship là thuật toán có thể lớn dần, cần đăng ký DI, mở để thêm loại mới

<details><summary>Đáp án</summary>

**D.** 📖 🔍 bảng *Hai công cụ*.
</details>

**A4.** `MembershipTier.FromName("gold")` trả về gì?
A) Một object mới bằng Gold
B) Chính instance `MembershipTier.Gold` (mỗi giá trị chỉ có một instance)
C) null
D) Exception vì sai hoa thường

<details><summary>Đáp án</summary>

**B.** Test `A_name_from_storage_or_a_request_becomes_the_same_value`.
</details>

**A5.** `Enumeration<TSelf>.All` tìm các giá trị bằng cách nào?
A) Đọc DB
B) Reflection trên các field `public static` có kiểu `TSelf`, sắp xếp theo `Value`
C) File cấu hình
D) Phải tự đăng ký

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 1*.
</details>

**A6.** `FastLaneShipping` dùng tính năng nào của smart enum để giảm 50% cho Gold trở lên?
A) So sánh thứ hạng: `request.Tier >= MembershipTier.Gold`
B) `switch`
C) Chuỗi `"Gold"`
D) Attribute

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 4*.
</details>

**A7.** CityNow nhận đơn ở vùng Remote thì sao?
A) Ném exception
B) Tính 70.000 đ
C) Trả về `Result` lỗi `shipping.zone_not_served`, và đơn vẫn ở Draft
D) Tự đổi sang EcoPost

<details><summary>Đáp án</summary>

**C.** Test `An_order_cannot_be_placed_with_a_carrier_that_does_not_serve_the_zone`.
</details>

**A8.** Vì sao các strategy phí ship nằm ở Domain?
A) Domain chứa mọi thứ
B) Bảng giá đã thoả thuận với hãng là luật nghiệp vụ thuần, không I/O
C) Vì DI không dùng được ở Infrastructure
D) Do NetArchTest bắt buộc

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Strategy thuộc Domain hay Infrastructure?*
</details>

**A9.** Nếu phí phải hỏi API báo giá của hãng thì nên làm gì?
A) Gọi `HttpClient` trong Domain
B) Bỏ Strategy
C) Đưa cả PricingService lên API
D) Khai báo một port (ví dụ `ICarrierRates`), adapter trong Infrastructure cài đặt nó

<details><summary>Đáp án</summary>

**D.**
</details>

**A10.** `ShippingCarriers` (factory) nằm ở tầng nào, và vì sao?
A) Domain, vì là luật
B) Application, vì nó dùng container DI (`GetKeyedService`) để tìm strategy theo mã
C) Api
D) Infrastructure

<details><summary>Đáp án</summary>

**B.** 📖 🔍 và 🛠️ *Bước 5*.
</details>

**A11.** Khách gửi `carrier = "pigeon"` thì sao?
A) 500
B) Dùng EcoPost
C) 400 problem với `code` = `shipping.unknown_carrier` (từ `Result`, không exception)
D) 404

<details><summary>Đáp án</summary>

**C.** Test `An_unknown_carrier_is_a_400_problem`.
</details>

**A12.** Test nào bắt lỗi "thêm class strategy mới nhưng quên đăng ký DI"?
A) `Every_shipping_strategy_of_the_domain_is_registered_under_its_code`
B) Không test nào
C) Test integration
D) Test kiến trúc NetArchTest

<details><summary>Đáp án</summary>

**A.** 📖 💥 kịch bản 2.
</details>

**A13.** Vì sao đổi enum sang smart enum mà **không** cần migration?
A) EF tự migrate
B) Cột cũ đã là text chứa tên, và `HasConversion(t => t.Name, s => FromName(s))` vẫn lưu đúng tên đó
C) Không lưu tier
D) PostgreSQL tự hiểu

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 6*.
</details>

**A14.** Vì sao `MembershipTier tier = MembershipTier.Regular` làm tham số mặc định không compile?
A) Giá trị mặc định phải là hằng số lúc compile. Dùng `MembershipTier? tier = null` rồi `?? Regular`
B) Thiếu `using`
C) Smart enum không có Regular
D) Lỗi của xUnit

<details><summary>Đáp án</summary>

**A.** 📖 🧯.
</details>

**A15.** Trong test, vì sao `[InlineData]` truyền `"Gold"` thay vì `MembershipTier.Gold`?
A) Cho ngắn
B) Attribute chỉ nhận hằng số, nên truyền tên rồi `FromName`
C) Gold là private
D) Không có lý do

<details><summary>Đáp án</summary>

**B.**
</details>

**A16.** Break & Fix kịch bản 1 (switch quên nhánh `Days` của CityNow) lộ ra lúc nào?
A) Lúc compile
B) Không bao giờ
C) Lúc build Docker
D) Lúc chạy, khi có người chọn CityNow (`ArgumentOutOfRangeException`). Contract test bắt được trước khi lên production

<details><summary>Đáp án</summary>

**D.** 📖 💥.
</details>

**A17.** Không chọn hãng khi checkout thì đơn được tính phí ship thế nào?
A) Lỗi
B) `Delivery.Standard`: EcoPost nội thành, như trước Lab 22, nên test cũ vẫn xanh
C) FastLane
D) Miễn phí

<details><summary>Đáp án</summary>

**B.**
</details>

**A18.** Vì sao lab tự viết `Enumeration` thay vì dùng Ardalis.SmartEnum?
A) Ardalis không hỗ trợ .NET 10
B) Ardalis chậm
C) Chỉ ~60 dòng, không thêm dependency vào Domain, và các bản sau 9.0.0 của Ardalis.SmartEnum chuyển sang license thương mại
D) Ardalis bị deprecate

<details><summary>Đáp án</summary>

**C.** 📖 ⚖️.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Theo *Refactoring.Guru — Strategy*, ý định của Strategy là gì?
A) Định nghĩa một họ thuật toán, đặt mỗi thuật toán vào một class riêng, và làm các object của chúng hoán đổi được
B) Tạo một object duy nhất
C) Thông báo thay đổi
D) Bọc thêm hành vi

<details><summary>Đáp án</summary>

**A.** 📖 [Refactoring.Guru — Strategy](https://refactoring.guru/design-patterns/strategy).
</details>

**B2.** Cùng trang: context có chịu trách nhiệm chọn thuật toán không?
A) Có, luôn luôn
B) Không: client tạo strategy cụ thể và truyền cho context
C) Strategy tự chọn
D) Do framework chọn

<details><summary>Đáp án</summary>

**B.** 📖 [Refactoring.Guru — Strategy](https://refactoring.guru/design-patterns/strategy) — *Structure*.
</details>

**B3.** Cùng trang: nhược điểm nào liên quan đến ngôn ngữ hiện đại?
A) Không dùng được generic
B) Strategy không chạy trên .NET
C) Nhiều ngôn ngữ có hàm ẩn danh (lambda), nên có thể thay class và interface strategy bằng hàm
D) Không test được

<details><summary>Đáp án</summary>

**C.** 📖 [Refactoring.Guru — Strategy](https://refactoring.guru/design-patterns/strategy) — *Pros and Cons*.
</details>

**B4.** Cùng trang: Strategy khác Template Method ở điểm nào?
A) Giống nhau
B) Template Method dùng composition
C) Strategy chỉ dùng được một lần
D) Template Method dựa trên kế thừa, tĩnh ở mức class. Strategy dựa trên composition, đổi được ở mức object lúc chạy

<details><summary>Đáp án</summary>

**D.** 📖 [Refactoring.Guru — Strategy](https://refactoring.guru/design-patterns/strategy) — *Relations*.
</details>

**B5.** Cùng trang: khi nào Strategy là "làm phức tạp hoá"?
A) Khi chỉ có vài thuật toán và hiếm khi thay đổi
B) Khi có nhiều thuật toán
C) Khi cần đổi lúc chạy
D) Không bao giờ

<details><summary>Đáp án</summary>

**A.** 📖 [Refactoring.Guru — Strategy](https://refactoring.guru/design-patterns/strategy).
</details>

**B6.** Theo *Microsoft Learn — Enumeration classes*, enum là gì?
A) Một class đầy đủ
B) Một lớp vỏ mỏng của ngôn ngữ quanh một kiểu số nguyên
C) Một struct có hành vi
D) Một interface

<details><summary>Đáp án</summary>

**B.** 📖 [Enumeration classes](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/enumeration-classes-over-enum-types).
</details>

**B7.** Cùng trang: dùng enum cho luồng điều khiển bị gọi là gì?
A) Best practice
B) Bắt buộc trong DDD
C) Một code smell, dẫn tới code mong manh với nhiều câu lệnh điều khiển
D) Tối ưu hiệu năng

<details><summary>Đáp án</summary>

**C.** 📖 [Enumeration classes](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/enumeration-classes-over-enum-types).
</details>

**B8.** Cùng trang: base class `Enumeration` mẫu có những thành phần nào?
A) Chỉ `Name`
B) `Name`, `Id`, `GetAll<T>()`, `Equals` (so kiểu và `Id`), `CompareTo`
C) Chỉ `Parse`
D) Một `switch`

<details><summary>Đáp án</summary>

**B.** 📖 [Enumeration classes](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/enumeration-classes-over-enum-types).
</details>

**B9.** Cùng trang: Microsoft có nói phải luôn bỏ enum không?
A) Có
B) Có, vì enum bị deprecate
C) Chỉ trong microservices
D) Không: đây không phải chủ đề sống còn, và enum thường vẫn ổn khi cần sự đơn giản

<details><summary>Đáp án</summary>

**D.** 📖 [Enumeration classes](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/enumeration-classes-over-enum-types).
</details>

**B10.** Theo README của Ardalis.SmartEnum, `FromName` làm gì khi không tìm thấy tên?
A) Ném `SmartEnumNotFoundException` (còn `TryFromName` trả về false)
B) Trả null
C) Trả giá trị đầu tiên
D) Tạo giá trị mới

<details><summary>Đáp án</summary>

**A.** 📖 [Ardalis.SmartEnum](https://github.com/ardalis/SmartEnum).
</details>

**B11.** Theo README của Ardalis.SmartEnum, hai smart enum được so sánh bằng nhau dựa trên gì?
A) Name
B) Reference
C) Value
D) Hash của Name

<details><summary>Đáp án</summary>

**C.** 📖 [Ardalis.SmartEnum](https://github.com/ardalis/SmartEnum).
</details>

**B12.** Theo *Microsoft Learn — Keyed services*, key có bắt buộc là string không?
A) Có, bắt buộc
B) Không: key có thể là bất kỳ object nào, miễn kiểu đó cài đặt `Equals` đúng
C) Chỉ enum
D) Chỉ int

<details><summary>Đáp án</summary>

**B.** 📖 [Dependency injection — Keyed services](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/overview).
</details>
