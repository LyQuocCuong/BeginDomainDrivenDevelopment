# Lab 14 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Use case nào là **command**?
A) `GetOrderByIdQuery`
B) `CancelOrderCommand`
C) Danh sách đơn của khách
D) Tra cứu giá

<details><summary>Đáp án</summary>

**B.** Thay đổi state, có thể bị từ chối. 📖 🔍 *Command vs Query*.
</details>

**A2.** Query trong ShopFlow **không** được làm gì?
A) Đọc repository
B) Map sang DTO
C) Thay đổi state hoặc phát domain event
D) Trả null khi không thấy

<details><summary>Đáp án</summary>

**C.** 📖 🔍 bảng *Command vs Query*; 🧯.
</details>

**A3.** Command nên trả về gì?
A) Càng ít càng tốt: `Result` hoặc id
B) Cả aggregate
C) Toàn bộ danh sách đơn
D) `IQueryable`

<details><summary>Đáp án</summary>

**A.** 📖 🎤 câu 4.
</details>

**A4.** Vì sao không trả entity `Order` từ use case?
A) Vì chậm
B) Vì `Order` không serialize được
C) Vì C# cấm
D) Hợp đồng API dính vào domain model (lộ `DomainEvents`…), presentation có thể gọi method domain vượt qua use case

<details><summary>Đáp án</summary>

**D.** 📖 🔍 *Vì sao không trả entity*.
</details>

**A5.** `SendAsync(new PlaceOrderCommand(...))` biết kiểu trả về `Result<Guid>` nhờ đâu?
A) Cast thủ công
B) `PlaceOrderCommand : ICommand<Result<Guid>>` — compiler suy ra `TResult`
C) Đọc file cấu hình
D) Reflection lúc chạy

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Dispatcher*; 🛠️ *Bước 1*.
</details>

**A6.** Dispatcher dùng reflection như thế nào?
A) Mỗi request gọi `MethodInfo.Invoke`
B) Không dùng
C) Một lần cho mỗi loại request để dựng invoker generic, cache trong `ConcurrentDictionary`
D) Lúc compile

<details><summary>Đáp án</summary>

**C.** 📖 🔍; 🔭.
</details>

**A7.** Gửi một command không có handler thì sao?
A) `InvalidOperationException` — lỗi wiring, không phải lỗi nghiệp vụ
B) Trả `Result.Failure`
C) Bỏ qua
D) 404

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 2*; 🔭.
</details>

**A8.** Lợi ích của `AddHandlersFrom(assembly)`?
A) Chạy nhanh hơn
B) Thêm use case không phải sửa `DependencyInjection.cs`; không quên đăng ký
C) Bắt buộc bởi ASP.NET
D) Giảm số test

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 3*.
</details>

**A9.** Handler được đăng ký với lifetime nào?
A) Singleton
B) Transient
C) Scoped
D) Không đăng ký

<details><summary>Đáp án</summary>

**C.** Handler dùng repository (scoped). 📖 code `AddHandlersFrom`.
</details>

**A10.** Khuôn chung của command handler là gì?
A) Validate → trả DTO
B) Gọi query → trả entity
C) Lưu → load → gọi domain
D) Load aggregate → gọi method domain → lưu → phát event

<details><summary>Đáp án</summary>

**D.** 📖 🛠️ *Bước 4*.
</details>

**A11.** Test convention nào bắt lỗi trong Break & Fix?
A) `Use_cases_never_return_domain_objects`
B) `Every_use_case_has_exactly_one_handler`
C) `Domain_does_not_depend_on_frameworks`
D) `Every_error_code_is_unique`

<details><summary>Đáp án</summary>

**A.** 📖 💥.
</details>

**A12.** Trong Break & Fix, vì sao build vẫn xanh?
A) Compiler không biết quy ước "không trả domain object" — chỉ test convention biết
B) Vì có `#pragma`
C) Vì handler không được đăng ký
D) Build đỏ

<details><summary>Đáp án</summary>

**A.** 📖 💥 bước 2.
</details>

**A13.** Endpoint trong `Program.cs` sau Lab 14 làm gì?
A) Gọi repository
B) Chứa luật giá
C) HTTP → command/query → `IDispatcher` → HTTP
D) Tạo `Order` bằng `new`

<details><summary>Đáp án</summary>

**C.** 📖 🛠️ *Bước 5*.
</details>

**A14.** CQRS "đơn giản" trong Lab 14 nghĩa là gì?
A) Hai database
B) Event sourcing
C) Message broker
D) Cùng database, tách code đọc và ghi

<details><summary>Đáp án</summary>

**D.** Lab 17 tách read side thật. 📖 🔍.
</details>

**A15.** Command và query trong ShopFlow là kiểu gì (theo test convention)?
A) Class có setter
B) `sealed record` bất biến
C) Struct
D) Interface

<details><summary>Đáp án</summary>

**B.** 📖 🔭.
</details>

**A16.** Vì sao ShopFlow tự viết dispatcher thay vì MediatR mới nhất?
A) MediatR không hỗ trợ .NET 10
B) MediatR chậm
C) MediatR ≥ 13 có license thương mại cần license key
D) MediatR không có generic

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *Dispatcher: vì sao tự viết?*; CLAUDE.md.
</details>

**A17.** Handler gọi handler khác qua dispatcher là vấn đề vì sao?
A) Dùng dispatcher như service locator, luồng khó theo dõi; nên tách logic chung ra domain service
B) Không compile
C) Chậm hơn 10 lần
D) Không có vấn đề

<details><summary>Đáp án</summary>

**A.** 📖 🧯.
</details>

**A18.** `DomainEventDispatcher` ở Lab 14 thay đổi gì so với Lab 12?
A) Không phát event nữa
B) Phát trước khi lưu
C) Bỏ DI
D) Dựng `EventInvoker<TEvent>` một lần mỗi loại event thay vì `MethodInfo.Invoke` mỗi lần

<details><summary>Đáp án</summary>

**D.** 📖 🔍 *Dispatcher*.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Theo Fowler, CQRS cho phép điều gì cốt lõi?
A) Dùng một model để cập nhật khác với model để đọc
B) Bỏ database
C) Không cần test
D) Gộp đọc và ghi

<details><summary>Đáp án</summary>

**A.** 📖 [CQRS — Fowler](https://martinfowler.com/bliki/CQRS.html).
</details>

**B2.** Fowler nhận định thế nào về CQRS với đa số hệ thống?
A) Luôn nên dùng
B) CQRS thêm độ phức tạp rủi ro cho hầu hết hệ thống; nên rất thận trọng
C) Bắt buộc với DDD
D) Chỉ dùng với NoSQL

<details><summary>Đáp án</summary>

**B.** 📖 [CQRS — Fowler](https://martinfowler.com/bliki/CQRS.html) — *When to use it*.
</details>

**B3.** Theo Fowler, CQRS nên áp dụng ở phạm vi nào?
A) Toàn hệ thống
B) Chỉ trong UI
C) Chỉ một số phần cụ thể (một bounded context), không phải toàn hệ thống
D) Chỉ database

<details><summary>Đáp án</summary>

**C.** 📖 [CQRS — Fowler](https://martinfowler.com/bliki/CQRS.html) — *When to use it*.
</details>

**B4.** Theo Azure CQRS pattern, command nên được đặt theo kiểu nào?
A) "Set ReservationStatus to Reserved"
B) Tên bảng
C) CRUD (`UpdateRow`)
D) Tác vụ nghiệp vụ, ví dụ "Book hotel room"

<details><summary>Đáp án</summary>

**D.** 📖 [CQRS pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs) — *Solution*.
</details>

**B5.** Theo Azure CQRS pattern, đâu là vấn đề/cân nhắc khi dùng CQRS?
A) Tăng độ phức tạp, thách thức messaging, eventual consistency
B) Không scale được
C) Không bảo mật
D) Không tách được schema

<details><summary>Đáp án</summary>

**A.** 📖 [CQRS pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs) — *Problems and considerations*.
</details>

**B6.** Theo Azure CQRS pattern, khi nào CQRS **có thể không phù hợp**?
A) Khi số lần đọc nhiều hơn ghi
B) Khi domain/luật nghiệp vụ đơn giản và CRUD là đủ
C) Khi có task-based UI
D) Khi nhiều người cộng tác

<details><summary>Đáp án</summary>

**B.** 📖 [CQRS pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs) — *When to use this pattern*.
</details>

**B7.** Microsoft (*simplified CQRS*) định nghĩa CQS thế nào?
A) Mỗi class một database
B) Mỗi method vừa trả state vừa đổi state
C) Mỗi method hoặc trả state hoặc đổi state, không cả hai
D) Mỗi service một queue

<details><summary>Đáp án</summary>

**C.** Do Bertrand Meyer định nghĩa. 📖 [Apply simplified CQRS and DDD patterns](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/apply-simplified-microservice-cqrs-ddd-patterns).
</details>

**B8.** Microservice ordering của eShop áp dụng CQRS đơn giản thế nào?
A) Một database, hai model logic; DDD pattern chỉ ở phía command/giao dịch
B) Hai database đồng bộ bằng event
C) Event sourcing
D) Không tách gì

<details><summary>Đáp án</summary>

**A.** Query không bị ràng buộc bởi aggregate. 📖 [Apply simplified CQRS and DDD patterns](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/apply-simplified-microservice-cqrs-ddd-patterns).
</details>

**B9.** Theo Microsoft (*application layer*), command có tính chất nào?
A) Là sự kiện đã xảy ra
B) Được publish cho nhiều receiver
C) Có thể xử lý nhiều lần tuỳ ý
D) Mệnh lệnh, xử lý một lần, là yêu cầu có thể bị từ chối; gửi tới **một** receiver

<details><summary>Đáp án</summary>

**D.** 📖 [Implement the application layer using the Web API](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-application-layer-implementation-web-api) — *The command class*.
</details>

**B10.** Theo cùng bài, nên có bao nhiêu command handler cho mỗi command, và domain logic ở đâu?
A) Một handler cho nhiều command; logic trong handler
B) Một handler riêng cho mỗi command; mọi domain logic nằm trong class domain
C) Không cần handler
D) Nhiều handler; logic trong controller

<details><summary>Đáp án</summary>

**B.** 📖 [Implement the application layer using the Web API](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-application-layer-implementation-web-api) — *The Command handler class*.
</details>

**B11.** Bài *application layer* nêu lý do dùng Mediator pattern là gì?
A) Tăng tốc database
B) Bắt buộc bởi ASP.NET Core
C) Giảm coupling, cô lập mối quan tâm, và có chỗ gắn decorator/pipeline (log, validation)
D) Thay cho DI

<details><summary>Đáp án</summary>

**C.** 📖 [Implement the application layer using the Web API](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-application-layer-implementation-web-api) — *Use the Mediator pattern*.
</details>

**B12.** Theo Jimmy Bogard, bản Community (miễn phí) của MediatR v13 dành cho ai?
A) Mọi công ty
B) Chỉ cá nhân
C) Không có bản miễn phí
D) Công ty/cá nhân doanh thu dưới 5 triệu USD/năm, giáo dục, môi trường non-production

<details><summary>Đáp án</summary>

**D.** Vẫn cần license key (để audit). 📖 [AutoMapper and MediatR commercial editions launch today](https://www.jimmybogard.com/automapper-and-mediatr-commercial-editions-launch-today/).
</details>
