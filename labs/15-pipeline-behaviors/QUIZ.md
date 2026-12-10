# Lab 15 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Pipeline behavior thực chất là pattern nào?
A) Singleton
B) Decorator — bọc handler, làm việc trước/sau rồi gọi `next`
C) Factory
D) Observer

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Cross-cutting concern → Decorator*.
</details>

**A2.** Behavior đăng ký **trước** nằm ở đâu trong chuỗi?
A) Ngoài cùng
B) Trong cùng
C) Ngẫu nhiên
D) Không chạy

<details><summary>Đáp án</summary>

**A.** 📖 🔍; test `Behaviors_run_in_registration_order_outermost_first`.
</details>

**A3.** Vì sao `Pipeline.Run` duyệt behavior bằng `Reverse()`?
A) Cho nhanh
B) Bắt buộc bởi DI
C) Bọc từ trong ra ngoài: behavior cuối bọc handler trước, behavior đầu tiên thành lớp ngoài cùng
D) Để bỏ qua behavior

<details><summary>Đáp án</summary>

**C.** 📖 🛠️ *Bước 1*.
</details>

**A4.** Vì sao Logging đặt **ngoài** Validation?
A) Để log chậm hơn
B) Không quan trọng
C) Để validation không chạy
D) Để request bị từ chối vì sai định dạng vẫn được log

<details><summary>Đáp án</summary>

**D.** 📖 🔍; 🎤 câu 3.
</details>

**A5.** Điều nào là **input validation** (không phải invariant)?
A) Quantity phải từ 1 đến 999 trong request
B) Đơn đã thanh toán không được hủy
C) Khách tối đa 3 đơn chưa trả
D) Coupon hết hạn

<details><summary>Đáp án</summary>

**A.** Kiểm hình dạng request, không cần state. 📖 🔍 bảng *Validation đầu vào ≠ invariant*.
</details>

**A6.** ValidationBehavior trả về gì khi request sai và `TResult` là `Result<Guid>`?
A) Exception
B) `Result` thất bại với mã `validation.failed`, `ErrorType.Validation` và `Details` theo field
C) null
D) Gọi handler tiếp

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 2*.
</details>

**A7.** Một query trả `OrderDto?` nhận request không hợp lệ thì sao?
A) Trả null
B) Trả Result
C) Throw `ValidationException` — kiểu trả về không thể diễn đạt "không hợp lệ"
D) Bỏ qua validation

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *Fail fast và kiểu trả về*.
</details>

**A8.** Vì sao validator gọi `Sku.IsValid` thay vì viết regex riêng?
A) Luật format chỉ tồn tại một nơi (VO), validator và constructor dùng chung
B) Regex không chạy trong FluentValidation
C) Nhanh hơn
D) Bắt buộc

<details><summary>Đáp án</summary>

**A.** 📖 🔍; 🎤 câu 4.
</details>

**A9.** Sau Lab 15, constructor `Quantity` còn throw không?
A) Không, đã xoá
B) Chỉ trong test
C) Chỉ ở API
D) Có — lớp phòng thủ cuối nếu code nào bỏ qua pipeline

<details><summary>Đáp án</summary>

**D.** 📖 🔍; 💥 bước 4.
</details>

**A10.** Request có 4 lỗi field thì client nhận được bao nhiêu lỗi?
A) 1 — lỗi đầu tiên
B) 4 — mọi lỗi cùng lúc trong `details`
C) 0
D) Tuỳ thứ tự

<details><summary>Đáp án</summary>

**B.** Test `Every_field_error_is_reported_at_once`. 📖 🔭.
</details>

**A11.** Request đúng định dạng nhưng khách không tồn tại thì lỗi gì?
A) `validation.failed`
B) 500
C) `customer.not_found` — do handler/domain quyết định, không phải validator
D) Không lỗi

<details><summary>Đáp án</summary>

**C.** Test `Validation_checks_the_shape_of_the_request_not_business_rules_that_need_state`. 📖 🔍.
</details>

**A12.** LoggingBehavior ghi lỗi nghiệp vụ dự kiến (`Result` thất bại) ở mức nào?
A) Critical
B) Error
C) Không ghi
D) Information — lỗi dự kiến không phải sự cố

<details><summary>Đáp án</summary>

**D.** 📖 🛠️ *Bước 4*.
</details>

**A13.** LoggingBehavior làm gì với exception?
A) Log mức Error rồi `throw;` lại
B) Nuốt và trả mặc định
C) Chuyển thành `Result`
D) Bỏ qua

<details><summary>Đáp án</summary>

**A.** Test `A_crash_is_logged_as_an_error_and_rethrown`. 📖 🛠️ *Bước 4*.
</details>

**A14.** Trong Break & Fix, xoá ValidationBehavior dẫn tới gì trong API?
A) 400 như cũ
B) `quantity: 0` → `DomainException` từ VO → 500
C) 404
D) Không ảnh hưởng

<details><summary>Đáp án</summary>

**B.** 📖 💥.
</details>

**A15.** Test nào bảo đảm command mới không quên validator?
A) `Every_use_case_has_exactly_one_handler`
B) `Use_cases_never_return_domain_objects`
C) `Every_command_has_an_input_validator`
D) `Domain_does_not_depend_on_frameworks`

<details><summary>Đáp án</summary>

**C.** 📖 🛠️ *Bước 3*.
</details>

**A16.** Behavior được đăng ký vào DI như thế nào?
A) Open generic: `AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>))`
B) Mỗi command một dòng
C) Singleton cụ thể
D) Không cần đăng ký

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 5*.
</details>

**A17.** Thêm một cross-cutting concern mới (đo SLA) cần sửa gì?
A) Mọi handler
B) Domain
C) Controller
D) Một class behavior + một dòng đăng ký

<details><summary>Đáp án</summary>

**D.** 📖 🔭.
</details>

**A18.** Fail fast trong lab nghĩa là gì?
A) Crash ngay
B) Request sai không load aggregate, không chạm DB — trả lỗi trước handler
C) Bỏ log
D) Retry ngay

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Fail fast*.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** FluentValidation 12 hỗ trợ những runtime nào?
A) .NET Framework 4.8
B) Chỉ .NET 6
C) .NET 8 trở lên (bao gồm .NET 10)
D) Mọi phiên bản

<details><summary>Đáp án</summary>

**C.** Runtime cũ dùng FluentValidation 11. 📖 [FluentValidation docs](https://docs.fluentvalidation.net/en/latest/).
</details>

**B2.** Theo tài liệu FluentValidation (*Collections*), `RuleForEach` làm gì?
A) Chạy rule cho từng phần tử của collection
B) Chạy một lần cho cả collection
C) Sắp xếp collection
D) Chỉ đếm phần tử

<details><summary>Đáp án</summary>

**A.** 📖 [Collections](https://docs.fluentvalidation.net/en/latest/collections.html).
</details>

**B3.** `ChildRules` (từ 8.5) dùng để làm gì?
A) Đăng ký DI
B) Viết rule cho phần tử con ngay tại chỗ (in-line) mà không cần class validator riêng
C) Bỏ qua phần tử con
D) Chạy bất đồng bộ

<details><summary>Đáp án</summary>

**B.** Cách khác: `SetValidator(new OrderValidator())`. 📖 [Collections](https://docs.fluentvalidation.net/en/latest/collections.html).
</details>

**B4.** Placeholder nào hiển thị vị trí phần tử trong message?
A) `{PropertyName}`
B) `{Index}`
C) `{Position}`
D) `{CollectionIndex}`

<details><summary>Đáp án</summary>

**D.** 📖 [Collections](https://docs.fluentvalidation.net/en/latest/collections.html).
</details>

**B5.** Theo tài liệu FluentValidation (*ASP.NET Core*), vì sao auto-validation qua pipeline của ASP.NET có hạn chế?
A) Pipeline đó không bất đồng bộ (rule async gây exception) và chỉ cho MVC, không dùng được với Minimal API
B) Quá nhanh
C) Không hỗ trợ class
D) Cần license

<details><summary>Đáp án</summary>

**A.** 📖 [ASP.NET Core](https://docs.fluentvalidation.net/en/latest/aspnet.html).
</details>

**B6.** Tác giả FluentValidation khuyên gì về cách auto-validation đó cho dự án mới?
A) Bắt buộc dùng
B) Chỉ dùng với Blazor
C) Không còn khuyến nghị cho dự án mới; vẫn có cho dự án legacy
D) Đã bị xoá hoàn toàn

<details><summary>Đáp án</summary>

**C.** 📖 [ASP.NET Core](https://docs.fluentvalidation.net/en/latest/aspnet.html).
</details>

**B7.** `AddValidatorsFromAssembly...` mặc định đăng ký validator với lifetime nào?
A) Singleton
B) Scoped
C) Transient
D) Không đăng ký

<details><summary>Đáp án</summary>

**B.** 📖 [Dependency Injection](https://docs.fluentvalidation.net/en/latest/di.html).
</details>

**B8.** Theo tài liệu DI của FluentValidation, lifetime nào "đơn giản và an toàn nhất"?
A) Singleton
B) Scoped
C) Static
D) Transient

<details><summary>Đáp án</summary>

**D.** Singleton không được khuyến nghị nếu chưa có kinh nghiệm. 📖 [Dependency Injection](https://docs.fluentvalidation.net/en/latest/di.html).
</details>

**B9.** Refactoring.Guru mô tả Decorator còn có tên gọi nào?
A) Wrapper
B) Adapter
C) Facade
D) Builder

<details><summary>Đáp án</summary>

**A.** 📖 [Decorator](https://refactoring.guru/design-patterns/decorator).
</details>

**B10.** Theo Refactoring.Guru, wrapper trong Decorator có đặc điểm gì?
A) Có interface khác hẳn target
B) Kế thừa target
C) Có cùng tập method với target và chuyển tiếp mọi request cho nó
D) Thay thế target hoàn toàn

<details><summary>Đáp án</summary>

**C.** 📖 [Decorator](https://refactoring.guru/design-patterns/decorator).
</details>

**B11.** Nhược điểm nào của Decorator được Refactoring.Guru nêu ra?
A) Không mở rộng được hành vi
B) Khó cài đặt sao cho hành vi không phụ thuộc thứ tự trong chồng decorator
C) Bắt buộc kế thừa
D) Không thêm/bớt được lúc chạy

<details><summary>Đáp án</summary>

**B.** Vì vậy ShopFlow test thứ tự behavior. 📖 [Decorator](https://refactoring.guru/design-patterns/decorator) — *Pros and Cons*.
</details>

**B12.** Bài *application layer* của Microsoft lấy ví dụ behavior nào trong pipeline của eShop?
A) CacheBehavior và RetryBehavior
B) AuthBehavior và RateLimitBehavior
C) OutboxBehavior
D) LogBehavior và ValidatorBehavior

<details><summary>Đáp án</summary>

**D.** 📖 [Implement the application layer using the Web API](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-application-layer-implementation-web-api) — *Use the Mediator pattern*.
</details>
