# Interview bank — câu hỏi phỏng vấn DDD & Clean Architecture

> Gom từ mục 🎤 của các lab (bổ sung dần). Dùng để ôn trước phỏng vấn: đọc câu hỏi, tự trả lời thành tiếng, rồi mở lab để đối chiếu.

| Lab | Câu hỏi |
|---|---|
| 00 | Anemic Domain Model là gì? Có phải lúc nào cũng xấu? |
| 00 | Khi nào bạn KHÔNG dùng DDD? |
| 00 | Transaction Script khác Domain Model thế nào? |
| 00 | Strategic design và tactical design khác nhau thế nào? Cái nào quan trọng hơn? |
| 00 | Characterization test là gì, vì sao viết trước khi refactor? |
| 01 | Ubiquitous Language là gì? Khác glossary thông thường ở đâu? |
| 01 | Làm sao biết code đang "nói" đúng ngôn ngữ nghiệp vụ? |
| 01 | Hai phòng ban dùng cùng một từ với nghĩa khác nhau — xử lý thế nào? |
| 01 | Có nên dịch tên class sang tiếng Việt cho khớp ngôn ngữ nghiệp vụ không? |
| 02 | Event Storming là gì, vì sao lấy domain event làm trung tâm? |
| 02 | Phân biệt command, event và policy. |
| 02 | Pivotal event và hotspot dùng để làm gì? |
| 02 | Vì sao "OrderUpdated" là event tồi? |
| 02 | Từ board Event Storming ra aggregate và bounded context thế nào? |
| 03 | Subdomain khác Bounded Context thế nào? |
| 03 | Core, Supporting, Generic subdomain — chiến lược đầu tư khác nhau ra sao? |
| 03 | Làm sao xác định ranh giới bounded context? |
| 03 | Hai context cùng cần thông tin "sản phẩm" — có nên dùng chung class? |
| 03 | Bounded context có phải là microservice? |
| 04 | Context Map là gì? Upstream/downstream nghĩa là gì? |
| 04 | Anticorruption Layer là gì? Khi nào dùng, khi nào không? |
| 04 | Open Host Service khác Published Language thế nào? |
| 04 | Conformist vs ACL — chọn thế nào? |
| 04 | Làm sao để upstream đổi mà downstream không vỡ? |
| 05 | Clean Architecture là gì? Dependency Rule nói gì? |
| 05 | Onion, Hexagonal (Ports & Adapters), Clean Architecture khác nhau ở đâu? |
| 05 | Composition root là gì, vì sao chỉ có một? |
| 05 | Làm sao bảo đảm kiến trúc không bị phá theo thời gian? |
| 06 | Value Object là gì? Khác Entity thế nào? |
| 06 | Primitive obsession là gì? Ví dụ thực tế? |
| 06 | `record` hay base class `ValueObject` — chọn thế nào? |
| 06 | Vì sao Value Object phải bất biến? |
| 07 | Entity bằng nhau khi nào? |
| 07 | Strongly-typed ID có lợi gì? Chi phí? |
| 07 | Guid v4, Guid v7 hay identity của DB? |
| 08 | Aggregate là gì? Aggregate root làm nhiệm vụ gì? |
| 08 | Invariant là gì? Cho ví dụ. |
| 08 | Vì sao không expose `List<T>` của aggregate ra ngoài? |
| 08 | "Tell, don't ask" là gì? |
| 09 | Bốn quy tắc thiết kế aggregate của Vaughn Vernon? |
| 09 | Vì sao tham chiếu aggregate khác bằng ID? |
| 09 | Aggregate lớn gây vấn đề gì? |
| 09 | Một use case cần sửa hai aggregate — làm sao? |
| 10 | Domain service khác application service thế nào? |
| 10 | Khi nào tạo domain service? |
| 10 | DDD trilemma (purity, completeness, performance) là gì? |
| 10 | Double dispatch trong DDD là gì? |
| 11 | Factory trong DDD dùng khi nào? |
| 11 | Tạo aggregate từ aggregate khác (`Cart.Checkout`) — ưu nhược? |
| 11 | Register khác Reconstitute thế nào? |
| 11 | Test Data Builder giải quyết vấn đề gì? |
| 12 | Domain event là gì? Đặt tên thế nào? |
| 12 | "Collect then dispatch" vs static `DomainEvents.Raise`? |
| 12 | Phát domain event trước hay sau commit? |
| 12 | Domain event khác integration event thế nào? |
| 12 | Handler của domain event đặt ở layer nào? |
| 12 | Một domain event có nhiều handler: một handler lỗi thì sao? |
| 12 | Handler B phải chạy sau handler A thì làm thế nào? |
| 12 | Event tên `OrderPlacing` hay `SendEmailRequested` có ổn không? |
| 13 | Exception hay Result cho lỗi nghiệp vụ? |
| 13 | Nhược điểm của Result pattern? |
| 13 | Mã lỗi để làm gì khi đã có message? |
| 13 | Invariant bị vi phạm thì throw hay Result? |
| 13 | Ánh xạ lỗi domain sang HTTP ở đâu? |
| 14 | CQRS là gì? Khác CQS thế nào? |
| 14 | Khi nào KHÔNG nên dùng CQRS? |
| 14 | Mediator/dispatcher mang lại gì? Nhược điểm? |
| 14 | Command nên trả về gì? |
| 14 | Bạn còn dùng MediatR không? |
| 15 | Pipeline behavior là gì? Liên quan pattern nào? |
| 15 | Validation đặt ở đâu trong Clean Architecture + DDD? |
| 15 | Thứ tự behavior có quan trọng không? |
| 15 | Làm sao tránh viết luật format hai lần (validator và VO)? |
| 15 | Lỗi validation trả về như thế nào? |
| 16 | Repository trong DDD khác DAO / generic repository thế nào? |
| 16 | DbContext đã là Repository + UoW, sao còn bọc? |
| 16 | Map value object bằng EF Core thế nào? |
| 16 | Khi nào dispatch domain event? |
| 16 | DbContext nên có lifetime gì? |
| 17 | Query trong CQRS có nên dùng repository và aggregate không? |
| 17 | N+1 là gì, phát hiện và sửa thế nào? |
| 17 | `AsNoTracking` làm gì, khi nào dùng? |
| 17 | Offset hay keyset pagination? |
| 17 | Read model có phải là bảng riêng không? |
| 18 | Lost update là gì? Aggregate có tự chống được không? |
| 18 | Optimistic concurrency trong EF Core hoạt động thế nào? |
| 18 | Bắt được DbUpdateConcurrencyException rồi làm gì? |
| 18 | Version thuộc về đâu trong DDD? |
| 18 | Khi nào chọn pessimistic lock? |
| 19 | Có nên trả entity/aggregate trực tiếp từ API? |
| 19 | Problem Details là gì? Vì sao dùng? |
| 19 | Xử lý exception toàn cục trong ASP.NET Core thế nào? |
| 19 | Versioning API thế nào? |
| 19 | Presentation layer trong Clean Architecture chứa gì? |
| 20 | Bạn test một ứng dụng DDD thế nào? |
| 20 | Có nên dùng EF Core InMemory provider cho test? |
| 20 | Object Mother vs Test Data Builder? |
| 20 | Có nên mock aggregate trong unit test? |
| 20 | Làm sao để test integration không làm chậm vòng phát triển? |
| 21 | State Pattern là gì? Khi nào dùng? |
| 21 | State Pattern khác State Machine thế nào? |
| 21 | Order có 10 trạng thái. Bạn thiết kế thế nào? |
| 21 | Có nên dùng thư viện state machine trong Domain? |
| 21 | Test một state machine thế nào? |
| 22 | Strategy pattern là gì? Ví dụ thực tế? |
| 22 | Smart enum (Enumeration class) khác enum thế nào? Khi nào dùng? |
| 22 | Smart enum và Strategy: chọn cái nào? |
| 22 | Bạn chọn strategy lúc chạy thế nào trong .NET? |
| 22 | Lưu một smart enum bằng EF Core thế nào? |
| 23 | Specification pattern là gì, giải quyết vấn đề gì? |
| 23 | Vì sao dùng Expression thay vì Func? |
| 23 | Ghép hai Expression bằng And thế nào? Có bẫy gì? |
| 23 | Specification có nhược điểm gì? |
| 23 | Specification và Repository liên quan thế nào? |
| 24 | Chain of Responsibility là gì? Cho ví dụ trong .NET. |
| 24 | CoR khác Pipeline và Decorator thế nào? |
| 24 | Làm sao đảm bảo thứ tự áp giảm giá không bị đổi nhầm? |
| 24 | Khi nào nên dùng rules engine? |
| 24 | Trần giảm giá 50% đặt ở đâu? Hoá đơn ghi thế nào? |
| 25 | Decorator pattern là gì? Ví dụ trong .NET? |
| 25 | Decorator khác pipeline behavior (MediatR / dispatcher) thế nào? |
| 25 | Đăng ký decorator trong DI của .NET thế nào? |
| 25 | Có nên cache repository không? |
| 25 | Retry an toàn khi nào? |
| 26 | Double dispatch là gì? Ví dụ trong DDD? |
| 26 | Vì sao không inject service vào entity qua constructor/DI? |
| 26 | Policy khác Strategy và Specification thế nào? |
| 26 | Khi nào dùng Visitor? |
| 26 | Luật "chỉ chủ đơn được huỷ" nên đặt ở đâu? Có phải authorization không? |
| 27 | Modular Monolith là gì? Khác monolith "thường" và microservices thế nào? |
| 27 | Các module giao tiếp với nhau thế nào? Khi nào đồng bộ, khi nào bất đồng bộ? |
| 27 | Domain event khác integration event thế nào? |
| 27 | Ranh giới module được giữ bằng cách nào khi mọi thứ build chung một solution? |
| 27 | Có nên bắt đầu dự án mới bằng microservices? |
| 28 | Dual-write problem là gì? Cho ví dụ. |
| 28 | Transactional Outbox hoạt động thế nào? |
| 28 | At-least-once, at-most-once, exactly-once khác nhau thế nào? Outbox cho cái nào? |
| 28 | Làm consumer idempotent bằng cách nào? |
| 28 | Outbox có nhược điểm gì? Scale thế nào? |
| 29 | Đã có message broker, sao còn cần outbox? |
| 29 | Wolverine có durable inbox, sao còn tự giữ inbox `EventId`? |
| 29 | Exactly-once delivery có tồn tại không? |
| 29 | Retry vô hạn có gì sai? |
| 29 | Dead-letter queue đầy thì làm gì? |
| 29 | Fanout, direct, topic khác nhau ra sao? |
| 29 | Làm sao đổi một integration event mà không làm vỡ consumer? |
| 29 | Sao không để message handler tự gọi thẳng repository của module khác cho nhanh? |
| 29 | Ack tự động (auto-ack) của RabbitMQ nguy hiểm thế nào? |
| 29 | Test code bất đồng bộ qua broker thế nào cho ổn định? |
| 30 | Anti-Corruption Layer là gì, khác Adapter thế nào? |
| 30 | Khi nào KHÔNG cần ACL? |
| 30 | Translator có được chứa business rule không? |
| 30 | Bạn xác thực webhook thế nào? |
| 30 | Nhà cung cấp gửi một thông báo 3 lần. Làm sao đơn chỉ được trả một lần? |
| 30 | Vì sao không dùng `==` để so chữ ký? |
| 30 | Gọi API hoàn tiền bị timeout. Retry không? |
| 30 | Test code gọi HTTP bên ngoài thế nào? |
| 30 | Làm sao chắc đồng đội không dùng `"00"` ở chỗ khác? |
| 30 | ACL nên ở trong module hay thành service riêng? |
| 31 | Saga là gì? Khác distributed transaction thế nào? |
| 31 | Choreography và orchestration: chọn thế nào? |
| 31 | Compensating transaction có phải rollback không? |
| 31 | Pivot transaction là gì? |
| 31 | Message đến trùng hoặc sai thứ tự thì saga xử lý sao? |
| 31 | Reservation pattern là gì, vì sao cần khi đã có saga? |
| 31 | Timeout trong saga làm thế nào? |
| 31 | Lỗi khi bù trừ thì sao? |
| 31 | Saga có chứa business rule không? |
| 31 | Saga thiếu isolation gây ra vấn đề gì, xử lý thế nào? |
| 32 | Event Sourcing là gì? Khác "lưu domain event" thế nào? |
| 32 | Vì sao `Apply` không được kiểm tra business rule? |
| 32 | Optimistic concurrency trong event store hoạt động thế nào? |
| 32 | Một stream nên chứa gì? Có nên một stream cho tất cả? |
| 32 | Snapshot là gì? Khi nào cần? |
| 32 | Event đã lưu bị sai thì sửa thế nào? |
| 32 | Thay đổi schema event (versioning) thế nào? |
| 32 | Query "tất cả SKU sắp hết hàng" trong ES làm sao? |
| 32 | Khi nào không nên dùng Event Sourcing? |
| 32 | Event store khác message broker (Kafka) thế nào? |
| 32 | "Temporal query" là gì? |
| 33 | Projection / read model trong Event Sourcing là gì? |
| 33 | Inline và async projection khác nhau thế nào? Chọn ra sao? |
| 33 | Eventual consistency là gì? Xử lý trên UI ra sao? |
| 33 | Vì sao projection phải idempotent? Làm thế nào? |
| 33 | Rebuild projection là gì? Khi nào cần? |
| 33 | Checkpoint / high water mark là gì? |
| 33 | Có nên để aggregate ra quyết định dựa trên read model async? |
| 33 | 202 Accepted khác 201 Created / 200 OK thế nào trong ngữ cảnh này? |
| 33 | Projection có được gửi email / gọi API ngoài không? |
| 33 | Multi-stream projection là gì? Idempotency khác gì? |
| 33 | Read-your-writes consistency là gì? |
| 33 | Update 100 đơn = 100 domain event = 100 tin SignalR = màn hình query 100 lần. Sửa thế nào? |
| 33 | Throttle và debounce khác nhau thế nào? Chọn cái nào ở server? |
| 33 | Tin SignalR có cần đi qua outbox không? |
| 34 | Strangler Fig pattern là gì? |
| 34 | Vì sao không viết lại toàn bộ? |
| 34 | Seam là gì? Seam của lab này là gì? |
| 34 | Characterization test khác unit test thông thường thế nào? |
| 34 | Branch by abstraction là gì? Khác feature branch thế nào? |
| 34 | Làm sao biết hệ thống mới không làm mất tính năng? |
| 34 | Trong lúc chuyển, dữ liệu ở hai nơi thì xử lý thế nào? |
| 34 | ACL đóng vai trò gì trong Strangler? |
| 34 | Facade có rủi ro gì? |
| 34 | Khi nào KHÔNG dùng Strangler Fig? |
| 34 | Đơn vị chuyển nên là gì? |
| 35 | Khi nào nên tách một microservice? |
| 35 | Monolith First là gì? Modular monolith giúp gì khi tách? |
| 35 | Database per service nghĩa là gì? Khó ở đâu? |
| 35 | Làm sao thay distributed transaction? |
| 35 | Gọi HTTP đồng bộ giữa services có rủi ro gì? Phòng thủ thế nào? |
| 35 | Circuit breaker hoạt động thế nào? |
| 35 | Vì sao retry có thể làm sự cố tệ hơn? |
| 35 | Version contract giữa services thế nào? |
| 35 | .NET Aspire là gì? Nó không phải là gì? |
| 35 | Observability trong hệ phân tán cần gì? |
| 35 | Service discovery giải quyết gì? |
| 36 | Bạn bắt đầu một tính năng mới theo DDD thế nào? |
| 36 | Nhận ra god aggregate thế nào? Tách ra sao? |
| 36 | Idempotency nên nằm ở đâu: inbox table hay domain? |
| 36 | Domain event và integration event khác nhau thế nào? Publish gì ra ngoài? |
| 36 | CRUD event sai ở đâu? |
| 36 | Anemic domain model là gì? Bao giờ thì chấp nhận được? |
| 36 | Vì sao không dùng shared database giữa các context? |
| 36 | Hai context cùng có khái niệm "tier". Dùng chung class được không? |
| 36 | Thế nào là over-engineering trong DDD? Ví dụ trong dự án của bạn? |
| 36 | Làm sao giữ một quyết định kiến trúc không bị "trôi" sau 6 tháng? |
| 36 | Hai module trong một process cùng subscribe một event qua broker. Có gì phải để ý? |
| 36 | Bạn review một PR theo DDD thế nào? |
| 37 | DDD có hợp với bulk update không? |
| 37 | `ExecuteUpdate` làm mất những gì so với load rồi save? |
| 37 | "Một transaction chỉ sửa một aggregate". Chunk 100 đơn có vi phạm không? |
| 37 | Import file 50.000 dòng, thiết kế thế nào? |
| 37 | Đã kiểm tra trùng bằng `SELECT` rồi, còn cần unique index không? |
| 37 | Làm sao để luật không bị viết hai lần, ở C# và SQL? |
