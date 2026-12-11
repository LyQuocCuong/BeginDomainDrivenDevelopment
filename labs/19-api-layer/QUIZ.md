# Lab 19 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Endpoint trong ShopFlow được phép làm gì?
A) Load aggregate và sửa
B) Dịch HTTP ⇄ use case: tạo command/query, gọi dispatcher, dịch Result → HTTP
C) Kiểm luật nghiệp vụ
D) Mở DbContext

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Presentation layer*.
</details>

**A2.** Test nào bảo đảm endpoint không chạm aggregate/repository/EF?
A) `Endpoints_never_touch_aggregates_repositories_or_EF`
B) `Query_handlers_never_use_repositories`
C) `Domain_does_not_depend_on_frameworks`
D) `An_order_is_exposed_as_its_DTO_and_nothing_else`

<details><summary>Đáp án</summary>

**A.** 📖 🔍.
</details>

**A3.** Vì sao request contract (`PlaceOrderRequest`) tách khỏi `PlaceOrderCommand`?
A) Cho nhiều file hơn
B) Bắt buộc bởi ASP.NET
C) API là hợp đồng công khai: đổi command không làm vỡ client, và client không set được thứ server quyết định
D) Command không serialize được

<details><summary>Đáp án</summary>

**C.** 📖 🔍 bảng.
</details>

**A4.** Trả thẳng `Order` ra JSON lộ ra những gì (đo trong lab)?
A) Không gì
B) Chỉ thêm `id`
C) Lỗi 500
D) `domainEvents`, `status` dạng số, value object dạng `{"value": …}`, thuộc tính tính toán

<details><summary>Đáp án</summary>

**D.** 📖 🔍; 💥.
</details>

**A5.** Media type của Problem Details là gì?
A) `application/problem+json`
B) `application/json+error`
C) `text/problem`
D) `application/error`

<details><summary>Đáp án</summary>

**A.** 📖 🔍.
</details>

**A6.** Client của ShopFlow nên `switch` trên member nào để xử lý lỗi?
A) `title`
B) `detail`
C) Extension `code` (ổn định, ví dụ `order.not_refundable`)
D) `traceId`

<details><summary>Đáp án</summary>

**C.** 📖 🔍 bảng member.
</details>

**A7.** Lỗi validation có thêm member nào?
A) `stack`
B) `errors` — lỗi theo từng field (`Lines[0].Quantity`)
C) `sql`
D) `fields`

<details><summary>Đáp án</summary>

**B.** Test `Invalid_input_is_a_400_validation_problem_with_every_field_error`.
</details>

**A8.** Ba nguồn lỗi và nơi xử lý — cặp nào **sai**?
A) Result → `ToProblem()`
B) Exception → `IExceptionHandler`
C) 404 route lạ → `UseStatusCodePages`
D) Lỗi nghiệp vụ → ném exception rồi để `IExceptionHandler` đoán

<details><summary>Đáp án</summary>

**D.** Lỗi nghiệp vụ là Result (Lab 13). 📖 🔍 *Ba nguồn lỗi*.
</details>

**A9.** Response 500 của `UnexpectedExceptionHandler` chứa gì?
A) Message và stack trace
B) Connection string để debug
C) Tên exception
D) Title chung, `code = internal`, `traceId` — không chi tiết nội bộ

<details><summary>Đáp án</summary>

**D.** Test `A_crash_is_a_500_problem_that_leaks_nothing`.
</details>

**A10.** `traceId` dùng để làm gì?
A) Khách đưa cho support để tìm đúng dòng log phía server
B) Phân trang
C) Concurrency
D) Xác thực

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 3*.
</details>

**A11.** JSON hỏng (`{ "customerId": `) trả gì?
A) 500
B) 400 problem
C) 200
D) 404

<details><summary>Đáp án</summary>

**B.** Test `Malformed_json_is_a_400_problem`; handler nhận `BadHttpRequestException`.
</details>

**A12.** Header `Location` của 201 được sinh thế nào?
A) Viết tay chuỗi
B) Không có
C) `CreatedAtRoute` theo tên route `GetOrder`
D) Từ request

<details><summary>Đáp án</summary>

**C.** 📖 🛠️ *Bước 1*.
</details>

**A13.** Versioning trong lab dùng cách nào?
A) Header
B) URL segment: `MapGroup("/api/v1")`
C) Query string
D) Không versioning

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Versioning*.
</details>

**A14.** Khi nào cần tăng lên `/api/v2`?
A) Mỗi lần deploy
B) Khi thêm field mới
C) Khi sửa bug
D) Khi có thay đổi breaking (đổi tên/kiểu field)

<details><summary>Đáp án</summary>

**D.** 📖 🔍.
</details>

**A15.** Test API chạy với adapter nào, vì sao?
A) In-memory — môi trường `Testing` không có connection string
B) PostgreSQL local
C) SQLite
D) EF InMemory provider

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 4*. Lab 20 chuyển sang PostgreSQL.
</details>

**A16.** Làm sao thay một service cho riêng một test API?
A) Sửa `Program.cs`
B) Biến toàn cục
C) `factory.WithWebHostBuilder(b => b.ConfigureServices(…))`
D) Không làm được

<details><summary>Đáp án</summary>

**C.** 📖 🛠️ *Bước 4*.
</details>

**A17.** `ConcurrencyConflictException` lọt ra từ một query được trả về thế nào?
A) 500
B) 409 problem `concurrency.conflict`
C) 400
D) Nuốt mất

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 3*.
</details>

**A18.** Break & Fix (trả aggregate) làm đỏ bao nhiêu test?
A) 0
B) 1
C) 4 — contract, 404 problem, architecture, crash
D) Tất cả

<details><summary>Đáp án</summary>

**C.** 📖 💥.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Theo *Handle errors in ASP.NET Core*, Developer Exception Page bật mặc định khi nào?
A) Luôn luôn
B) Khi app ở môi trường Development và tạo bằng `WebApplication.CreateBuilder`
C) Chỉ trong Production
D) Khi có `UseStatusCodePages`

<details><summary>Đáp án</summary>

**B.** 📖 [Handle errors](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling) — *Developer exception page*.
</details>

**B2.** Cùng trang: `IExceptionHandler` có method nào và lifetime gì?
A) `HandleAsync`, scoped
B) `OnException`, transient
C) `TryHandleAsync(HttpContext, Exception, CancellationToken)`, singleton
D) `Catch`, singleton

<details><summary>Đáp án</summary>

**C.** 📖 [Handle errors](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling) — *IExceptionHandler*.
</details>

**B3.** Cùng trang: `TryHandleAsync` trả `true` nghĩa là gì?
A) Các handler còn lại bị bỏ qua, và handler này phải tự viết toàn bộ response
B) Exception được ném lại
C) Chuyển cho handler tiếp theo
D) Bật Developer page

<details><summary>Đáp án</summary>

**A.** 📖 [Handle errors](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling).
</details>

**B4.** Cùng trang: đăng ký `IExceptionHandler` mà không gọi `app.UseExceptionHandler()` thì sao?
A) Vẫn chạy
B) Handler không làm gì cả
C) Lỗi biên dịch
D) Chỉ chạy trong Development

<details><summary>Đáp án</summary>

**B.** 📖 [Handle errors](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling).
</details>

**B5.** Cùng trang: gọi `app.UseExceptionHandler()` không tham số sẽ lỗi lúc khởi động trừ khi…
A) Có Developer page
B) Có `UseStatusCodePages`
C) Chạy Production
D) Có path/handler được đặt, hoặc đã gọi `AddProblemDetails`

<details><summary>Đáp án</summary>

**D.** 📖 [Handle errors](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling).
</details>

**B6.** Cùng trang: `UseStatusCodePages` có bắt exception không?
A) Không — nó chỉ cho status code không có body
B) Có
C) Chỉ exception HTTP
D) Chỉ trong Development

<details><summary>Đáp án</summary>

**A.** 📖 [Handle errors](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling) — *UseStatusCodePages*.
</details>

**B7.** RFC 9457 thay thế (obsoletes) RFC nào?
A) RFC 2616
B) RFC 7231
C) RFC 7807
D) RFC 9110

<details><summary>Đáp án</summary>

**C.** 📖 [RFC 9457](https://datatracker.ietf.org/doc/html/rfc9457).
</details>

**B8.** Theo RFC 9457, khi thiếu `type` thì giá trị được hiểu là gì?
A) `null`
B) `"about:blank"`
C) URL của request
D) `"error"`

<details><summary>Đáp án</summary>

**B.** 📖 [RFC 9457](https://datatracker.ietf.org/doc/html/rfc9457) — §3.1.1.
</details>

**B9.** Theo RFC 9457, `title` nên như thế nào?
A) Thay đổi mỗi lần xảy ra
B) Chứa stack trace
C) Ngắn, dễ đọc, không đổi giữa các lần xảy ra (trừ khi dịch)
D) Bằng `detail`

<details><summary>Đáp án</summary>

**C.** 📖 [RFC 9457](https://datatracker.ietf.org/doc/html/rfc9457) — §3.1.3.
</details>

**B10.** Theo RFC 9457, `detail` nên tập trung vào điều gì?
A) Giúp client sửa vấn đề, không phải thông tin debug
B) Stack trace
C) Tên server
D) Câu SQL

<details><summary>Đáp án</summary>

**A.** 📖 [RFC 9457](https://datatracker.ietf.org/doc/html/rfc9457) — §3.1.4; *Security Considerations*.
</details>

**B11.** Theo RFC 9457, client gặp extension member không biết thì sao?
A) Báo lỗi
B) Phải ignore
C) Dừng xử lý
D) Gửi lại request

<details><summary>Đáp án</summary>

**B.** Vì vậy thêm `code`, `errors` không làm vỡ client chuẩn. 📖 [RFC 9457](https://datatracker.ietf.org/doc/html/rfc9457) — §3.2.
</details>

**B12.** Theo *Minimal API route handlers*, tên endpoint (`WithName`) có tiêu chí gì?
A) Không phân biệt hoa thường, được trùng
B) Chỉ dùng cho log
C) Tuỳ ý, không ảnh hưởng gì
D) Phân biệt hoa thường, phải duy nhất toàn cục, và là operation ID của OpenAPI

<details><summary>Đáp án</summary>

**D.** 📖 [Route handlers](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/route-handlers) — *Named endpoints and link generation*.
</details>
