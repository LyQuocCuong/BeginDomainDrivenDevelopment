# Tài liệu tham khảo

> Mọi link dưới đây đã được kiểm tra còn hoạt động vào **2026-12-09** (curl HTTP 200 + đúng tiêu đề) trừ mục có ghi ngày khác.
> ⭐ = nên đọc trước. Khi thêm link mới: kiểm tra còn sống, ghi ngày, đặt đúng nhóm, rồi gắn vào mục 📚 của lab liên quan.

## Sách nền tảng (không có link miễn phí — tra cứu khi cần)

| Sách | Tác giả | Nên đọc khi |
|---|---|---|
| ⭐ *Learning Domain-Driven Design* (O'Reilly, 2021) | Vlad Khononov | Người mới — dễ đọc nhất, cả strategic + tactical + EventStorming |
| *Domain-Driven Design: Tackling Complexity in the Heart of Software* (2003, "Blue Book") | Eric Evans | Sách gốc; đọc Part II (building blocks) và Part IV (strategic) |
| *Implementing Domain-Driven Design* (2013, "Red Book") | Vaughn Vernon | Cách làm thực tế: aggregate, event, context map |
| *Domain-Driven Design Distilled* (2016) | Vaughn Vernon | Tóm tắt ~150 trang, đọc trong 1 cuối tuần |
| *Patterns, Principles, and Practices of Domain-Driven Design* (2015) | Scott Millett, Nick Tune | Rất nhiều ví dụ C# |
| *Clean Architecture* (2017) | Robert C. Martin | Dependency rule, boundaries |
| *Introducing EventStorming* (Leanpub) | Alberto Brandolini | Lab 02 |
| *Unit Testing Principles, Practices, and Patterns* (2020) | Vladimir Khorikov | Lab 20 — test domain model đúng cách |

## Tổng quan DDD

- ⭐ [DDD Reference](https://www.domainlanguage.com/ddd/reference/) — Eric Evans, bản tóm tắt chính thức mọi pattern (PDF miễn phí). *(Lab 00, 03, 04, 08)*
- ⭐ [Domain Driven Design](https://martinfowler.com/bliki/DomainDrivenDesign.html) — Martin Fowler, DDD là gì trong 1 trang. *(Lab 00)*
- [Anemic Domain Model](https://martinfowler.com/bliki/AnemicDomainModel.html) — Fowler, vì sao model "chỉ có getter/setter" là anti-pattern. *(Lab 00, 08, 36; đọc lại 2026-12-20)*
- [Evans Classification](https://martinfowler.com/bliki/EvansClassification.html) — Entity / Value Object / Service. *(Lab 06, 07, 10)*
- [DDD Part 1: Strategic DDD](https://vaadin.com/blog/ddd-part-1-strategic-domain-driven-design) — Vaadin, giải thích strategic design dễ hiểu. *(Lab 03, 04)*
- [Khalil Stemmler — DDD articles](https://khalilstemmler.com/articles/categories/domain-driven-design/) — loạt bài DDD dễ đọc (ví dụ TypeScript). *(tham khảo chung)*
- [awesome-ddd](https://github.com/heynickc/awesome-ddd) — danh sách tài nguyên DDD được cộng đồng duy trì. *(tham khảo chung)*

## Strategic Design (Module 0)

- ⭐ [Ubiquitous Language](https://martinfowler.com/bliki/UbiquitousLanguage.html) — Fowler. *(Lab 01)*
- ⭐ [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html) — Fowler. *(Lab 01, 03)*
- ⭐ [EventStorming](https://www.eventstorming.com/) — Alberto Brandolini, trang chính thức. *(Lab 02)*
- ⭐ [EventStorming Glossary & Cheat Sheet](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — DDD Crew, màu sticky & ký hiệu. *(Lab 02)*
- [DDD Starter Modelling Process](https://github.com/ddd-crew/ddd-starter-modelling-process) — DDD Crew, 8 bước từ Align → Code. *(Lab 02, 03, 36)*
- ⭐ [Core Domain Charts](https://github.com/ddd-crew/core-domain-charts) — DDD Crew, phân loại core/supporting/generic. *(Lab 03)*
- ⭐ [Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas) — DDD Crew. *(Lab 03)*
- ⭐ [Context Mapping](https://github.com/ddd-crew/context-mapping) — DDD Crew, các pattern quan hệ + ký hiệu. *(Lab 04)*
- [Using domain analysis to model microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/domain-analysis) — Azure Architecture Center, ví dụ drone delivery. *(Lab 03, 04)*
- [Identify microservice boundaries](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/microservice-boundaries) — Azure Architecture Center. *(Lab 35)*

## Tactical Design (Module 1)

- ⭐ [Effective Aggregate Design (3 phần, PDF)](https://www.dddcommunity.org/library/vernon_2011/) — Vaughn Vernon, 4 quy tắc thiết kế aggregate. *(Lab 08, 09, 36)*
- ⭐ [DDD_Aggregate](https://martinfowler.com/bliki/DDD_Aggregate.html) — Fowler. *(Lab 08)*
- [Aggregate Design Canvas](https://github.com/ddd-crew/aggregate-design-canvas) — DDD Crew. *(Lab 09, 36; đọc lại 2026-12-20)*
- ⭐ [Value Object](https://martinfowler.com/bliki/ValueObject.html) — Fowler. *(Lab 06)*
- [Using tactical DDD to design microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — Azure Architecture Center, tổng quan các building block. *(Lab 06–12)*
- Vladimir Khorikov — Enterprise Craftsmanship:
  - ⭐ [Value Object: a better implementation](https://enterprisecraftsmanship.com/posts/value-object-better-implementation/) *(Lab 06)*
  - [Nesting a Value Object inside an Entity](https://enterprisecraftsmanship.com/posts/nesting-value-object-inside-entity/) *(Lab 06, 16)*
  - ⭐ [Entity Base Class](https://enterprisecraftsmanship.com/posts/entity-base-class/) *(Lab 07)*
  - [Link to an aggregate: reference or Id?](https://enterprisecraftsmanship.com/posts/link-to-an-aggregate-reference-or-id/) *(Lab 09)*
  - ⭐ [Always-Valid Domain Model](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/) *(Lab 08, 13)*
  - ⭐ [Domain services vs Application services](https://enterprisecraftsmanship.com/posts/domain-vs-application-services/) *(Lab 10, 14)*
  - ⭐ [Domain model purity vs completeness (DDD Trilemma)](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/) *(Lab 10, 26; kiểm tra 2026-12-13)*
  - ⭐ [Error handling: Exception or Result?](https://enterprisecraftsmanship.com/posts/error-handling-exception-or-result/) *(Lab 13)*
  - [Validation and DDD](https://enterprisecraftsmanship.com/posts/validation-and-ddd/) *(Lab 13, 15)*
  - [Domain events: simple and reliable solution](https://enterprisecraftsmanship.com/posts/domain-events-simple-reliable-solution/) *(Lab 12, 28)*
  - [Specification pattern: C# implementation](https://enterprisecraftsmanship.com/posts/specification-pattern-c-implementation/) *(Lab 23; kiểm tra 2026-12-12)*
- ⭐ [Domain Events – Salvation](https://udidahan.com/2009/06/14/domain-events-salvation/) — Udi Dahan (2009). *(Lab 12)*
- ⭐ [A better domain events pattern](https://lostechies.com/jimmybogard/2014/05/13/a-better-domain-events-pattern/) — Jimmy Bogard (2014). *(Lab 12)*
- [C# records](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record) — Microsoft Learn, value equality của `record`. *(Lab 06, 07)*
- [Best practices for exceptions](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/exceptions) — Microsoft Learn. *(Lab 13)*

## Microsoft eBook: .NET Microservices — Architecture for Containerized .NET Applications (chương DDD & CQRS)

- ⭐ [Tackle business complexity with DDD and CQRS](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/) — trang mục lục chương. *(Lab 05, 14)*
- ⭐ [Design a DDD-oriented microservice](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/ddd-oriented-microservice) — các layer trong một service DDD. *(Lab 05)*
- [Design a microservice domain model](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-domain-model) *(Lab 07, 08)*
- [Seedwork (base classes & interfaces)](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/seedwork-domain-model-base-classes-interfaces) *(Lab 07)*
- ⭐ [Implement value objects](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/implement-value-objects) *(Lab 06, 16)*
- ⭐ [Use enumeration classes instead of enum types](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/enumeration-classes-over-enum-types) *(Lab 22; kiểm tra 2026-12-12)*
- [Dependency injection — Keyed services](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/overview) — `AddKeyedSingleton`, `[FromKeyedServices]`; từ .NET 10 `GetKeyedService(AnyKey)` ném lỗi. *(Lab 22; kiểm tra 2026-12-12)*
- [Validations in the domain model layer](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-model-layer-validations) *(Lab 13, 15)*
- ⭐ [Domain events: design and implementation](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation) *(Lab 12)*
- [Design the infrastructure persistence layer](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design) *(Lab 16)*
- ⭐ [Implement the persistence layer with EF Core](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-implementation-entity-framework-core) *(Lab 16)*
- [Apply simplified CQRS and DDD patterns](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/apply-simplified-microservice-cqrs-ddd-patterns) *(Lab 14)*
- ⭐ [Implement reads/queries in a CQRS microservice](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/cqrs-microservice-reads) *(Lab 17)*
- ⭐ [Implement the application layer using the Web API](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-application-layer-implementation-web-api) *(Lab 14, 15)*
- [Subscribing to events (integration events, outbox)](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events) — atomicity khi publish (event sourcing / log mining / outbox), ví dụ idempotent. *(Lab 28; kiểm tra 2026-12-16)*
- [dotnet/eShop](https://github.com/dotnet/eShop) — app mẫu chính thức của Microsoft (Ordering dùng DDD). *(Lab 05, 16)*

## Clean Architecture

- ⭐ [The Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) — Robert C. Martin (2012). *(Lab 05)*
- ⭐ [Common web application architectures](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) — Microsoft, Clean/Onion architecture trên ASP.NET Core. *(Lab 05)*
- [jasontaylordev/CleanArchitecture](https://github.com/jasontaylordev/CleanArchitecture) — template phổ biến nhất. *(Lab 05, 14)*
- [ardalis/CleanArchitecture](https://github.com/ardalis/CleanArchitecture) — template của Steve Smith. *(Lab 05)*
- [NetArchTest](https://github.com/BenMorris/NetArchTest) — viết architecture test. *(Lab 05, 27)*

## Application & Infrastructure (Module 2)

- [CQRS](https://martinfowler.com/bliki/CQRS.html) — Fowler (kèm cảnh báo khi nào không nên). *(Lab 14, 17)*
- ⭐ [CQRS pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs) — Azure Architecture Center; materialized view dựng từ event, regenerate bằng replay, read model trễ, consumer idempotent. *(Lab 14, 17, 33; kiểm tra lại 2026-12-19)*
- [AutoMapper and MediatR commercial editions launch today](https://www.jimmybogard.com/automapper-and-mediatr-commercial-editions-launch-today/) — Jimmy Bogard, điều kiện license MediatR. *(Lab 14)*
- [FluentValidation docs](https://docs.fluentvalidation.net/en/latest/) *(Lab 15)*
- [Decorator pattern](https://refactoring.guru/design-patterns/decorator) — Refactoring.Guru, nền tảng của pipeline behavior. *(Lab 15, 25; kiểm tra 2026-12-10)*
- [EF Core — Owned entity types](https://learn.microsoft.com/en-us/ef/core/modeling/owned-entities) *(Lab 16)*
- [EF Core — Complex types](https://learn.microsoft.com/en-us/ef/core/modeling/complex-types) *(Lab 16)*
- [EF Core — Value conversions](https://learn.microsoft.com/en-us/ef/core/modeling/value-conversions) *(Lab 16)*
- [EF Core — Backing fields](https://learn.microsoft.com/en-us/ef/core/modeling/backing-field) *(Lab 16)*
- [EF Core — Tracking vs. No-Tracking Queries](https://learn.microsoft.com/en-us/ef/core/querying/tracking) *(Lab 17; kiểm tra 2026-12-11)*
- ⭐ [EF Core — Pagination](https://learn.microsoft.com/en-us/ef/core/querying/pagination) — offset vs keyset. *(Lab 17; kiểm tra 2026-12-11)*
- [EF Core — Efficient querying](https://learn.microsoft.com/en-us/ef/core/performance/efficient-querying) — projection, N+1, tracking. *(Lab 17; kiểm tra 2026-12-11)*
- ⭐ [EF Core — Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency) *(Lab 18)*
- [Npgsql — Concurrency tokens (xmin)](https://www.npgsql.org/efcore/modeling/concurrency.html) *(Lab 18; kiểm tra 2026-12-11)*
- [Optimistic Offline Lock](https://martinfowler.com/eaaCatalog/optimisticOfflineLock.html) — Martin Fowler, PoEAA. *(Lab 18; kiểm tra 2026-12-11)*
- [Handle errors in ASP.NET Core (ProblemDetails, IExceptionHandler)](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling) *(Lab 19; kiểm tra 2026-12-12)*
- [RFC 9457 – Problem Details for HTTP APIs](https://datatracker.ietf.org/doc/html/rfc9457) *(Lab 19; kiểm tra 2026-12-12)*
- [Minimal API route handlers — route groups, named endpoints](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/route-handlers) *(Lab 19; kiểm tra 2026-12-12)*
- ⭐ [Integration tests in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests) *(Lab 20; kiểm tra 2026-12-12)*
- [Testcontainers for .NET](https://dotnet.testcontainers.org/) *(Lab 16, 20; kiểm tra 2026-12-12)*
- [EF Core — Client vs. Server Evaluation](https://learn.microsoft.com/en-us/ef/core/querying/client-eval) — chỉ projection cuối được đánh giá ở client; chỗ khác không dịch được → exception; `AsEnumerable`/`ToList` để cố ý. *(Lab 23; kiểm tra 2026-12-12)*
- ⭐ [EF Core — Choosing a testing strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy) — vì sao tránh in-memory provider. *(Lab 20; kiểm tra 2026-12-12)*
- ⭐ [The Practical Test Pyramid](https://martinfowler.com/articles/practical-test-pyramid.html) — Ham Vocke. *(Lab 20; kiểm tra 2026-12-12)*
- [Object Mother](https://martinfowler.com/bliki/ObjectMother.html) — Martin Fowler. *(Lab 20; kiểm tra 2026-12-12)*

## Design Patterns (Module 3)

- [refactoring.guru — State](https://refactoring.guru/design-patterns/state) *(Lab 21; kiểm tra 2026-12-12)*
- ⭐ [Stateless (GitHub)](https://github.com/dotnet-state-machine/stateless) — Apache-2.0, bản 5.21.0. *(Lab 21; kiểm tra 2026-12-12)*
- [Mermaid — State diagrams](https://mermaid.js.org/syntax/stateDiagram.html) *(Lab 21; kiểm tra 2026-12-12)*
- [refactoring.guru — Strategy](https://refactoring.guru/design-patterns/strategy) *(Lab 22; kiểm tra 2026-12-12)*
- [refactoring.guru — Factory Method](https://refactoring.guru/design-patterns/factory-method) *(Lab 11, 22)*
- [Ardalis.SmartEnum (GitHub)](https://github.com/ardalis/SmartEnum) — **9.0.0 là bản MIT cuối**, các bản sau chuyển license thương mại (NimbleTools); lab chỉ tham khảo, không dùng package. *(Lab 22; kiểm tra 2026-12-12)*
- ⭐ [Specifications (Evans & Fowler, PDF)](https://martinfowler.com/apsupp/spec.pdf) *(Lab 23; kiểm tra 2026-12-12)*
- [refactoring.guru — Composite](https://refactoring.guru/design-patterns/composite) *(Lab 23; kiểm tra 2026-12-12)*
- ⭐ [refactoring.guru — Chain of Responsibility](https://refactoring.guru/design-patterns/chain-of-responsibility) *(Lab 24; kiểm tra 2026-12-12)*
- [Rules Engine — Martin Fowler (bliki, 2009)](https://martinfowler.com/bliki/RulesEngine.html) — production rule system, chaining khó debug, "business tự viết luật" hiếm khi thành. *(Lab 24; kiểm tra 2026-12-12)*
- ⭐ [ASP.NET Core Middleware — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/) — chain thật trong .NET: `next`, short-circuit / terminal middleware, thứ tự. *(Lab 24; kiểm tra 2026-12-12)*
- ⭐ [refactoring.guru — Decorator](https://refactoring.guru/design-patterns/decorator) *(Lab 25; kiểm tra 2026-12-13)*
- ⭐ [Scrutor (GitHub)](https://github.com/khellang/Scrutor) — `Scan` + `Decorate`; MIT; bản 7.0.0 (NuGet, target net8.0/net10.0). *(Lab 25; kiểm tra 2026-12-13)*
- [Retry pattern — Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/patterns/retry) — cancel / retry ngay / retry sau delay, idempotency, log Information cho lần đầu, tránh retry lồng tầng. *(Lab 25; kiểm tra 2026-12-13)*
- [Cache-Aside pattern — Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/patterns/cache-aside) — đọc–trượt–nạp, expiration, không đảm bảo nhất quán, cache cục bộ nhiều instance. *(Lab 25; kiểm tra 2026-12-13)*
- ⭐ [refactoring.guru — Visitor and Double Dispatch](https://refactoring.guru/design-patterns/visitor-double-dispatch) *(Lab 26; kiểm tra 2026-12-13)*
- [refactoring.guru — Visitor](https://refactoring.guru/design-patterns/visitor) — ý định, ưu nhược điểm, cái giá khi thêm element. *(Lab 26; kiểm tra 2026-12-13)*
- ⭐ [Strengthening your domain: The double dispatch pattern — Jimmy Bogard (2010)](https://lostechies.com/jimmybogard/2010/03/30/strengthening-your-domain-the-double-dispatch-pattern/) — truyền domain service vào method của aggregate (`Fee.RecordPayment(amount, IBalanceCalculator)`). *(Lab 26; kiểm tra 2026-12-13)*
- [refactoring.guru — Builder](https://refactoring.guru/design-patterns/builder) *(Lab 11, 20)*
- [refactoring.guru — Adapter](https://refactoring.guru/design-patterns/adapter) · [Facade](https://refactoring.guru/design-patterns/facade) *(Lab 30; kiểm tra 2026-12-17)*

## Integration (Module 4)

- ⭐ [kgrzybek/modular-monolith-with-ddd](https://github.com/kgrzybek/modular-monolith-with-ddd) — Kamil Grzybek, ví dụ đầy đủ nhất. *(Lab 27)*
- [Kamil Grzybek blog](https://www.kamilgrzybek.com/) — loạt bài modular monolith. *(Lab 27)*
  - ⭐ [Modular Monolith: A Primer](https://www.kamilgrzybek.com/blog/posts/modular-monolith-primer) — monolith = một đơn vị deploy; module độc lập, theo nghiệp vụ, đóng gói, có contract. *(Lab 27; kiểm tra 2026-12-13)*
  - ⭐ [Modular Monolith: Integration Styles](https://www.kamilgrzybek.com/blog/posts/modular-monolith-integration-styles) — File Transfer / Shared Database Data / Direct Call / Messaging theo coupling, độ phức tạp, độ tươi dữ liệu. *(Lab 27; kiểm tra 2026-12-13)*
- [What Is a Modular Monolith? — Milan Jovanović](https://www.milanjovanovic.tech/blog/what-is-a-modular-monolith) *(Lab 27; kiểm tra 2026-12-13)*
- [Monolith First — Martin Fowler](https://martinfowler.com/bliki/MonolithFirst.html) *(Lab 27; kiểm tra 2026-12-13)*
- [EF Core — Custom Migrations History Table](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/history-table) — `MigrationsHistoryTable(name, schema)`. *(Lab 27; kiểm tra 2026-12-13)*
- [EF Core — Entity Types (table schema, ExcludeFromMigrations)](https://learn.microsoft.com/en-us/ef/core/modeling/entity-types) *(Lab 27; kiểm tra 2026-12-13)*
- ⭐ [Transactional outbox](https://microservices.io/patterns/data/transactional-outbox.html) — Chris Richardson: không 2PC, gửi khi và chỉ khi commit, relay có thể gửi trùng. *(Lab 28; kiểm tra 2026-12-16)*
- ⭐ [Idempotent consumer](https://microservices.io/patterns/communication-style/idempotent-consumer.html) — bảng `PROCESSED_MESSAGES` khoá `(subscriberId, messageID)` trong transaction của handler. *(Lab 28, 29; kiểm tra 2026-12-16)*
- ⭐ [The Outbox Pattern — Kamil Grzybek](https://www.kamilgrzybek.com/blog/posts/the-outbox-pattern) — bảng OutboxMessages, ghi trong `UnitOfWork.CommitAsync`, Quartz job, "Once-Or-More". *(Lab 28; kiểm tra 2026-12-16)*
- [Implementing the Outbox Pattern — Milan Jovanović](https://www.milanjovanovic.tech/blog/implementing-the-outbox-pattern) — PostgreSQL jsonb, index partial, `FOR UPDATE SKIP LOCKED`, logical replication. *(Lab 28; kiểm tra 2026-12-16)*
- ⭐ [Wolverine — Durable Messaging](https://wolverinefx.net/guide/durability/) — không 2PC; ghost message / race / gửi lỗi khi không có outbox; DurabilityAgent phục hồi; vẫn at-least-once. *(Lab 29; kiểm tra 2026-12-16)*
- ⭐ [Wolverine — Transactional Inbox and Outbox with EF Core](https://wolverinefx.net/guide/durability/efcore/outbox-and-inbox.html) — `MapWolverineEnvelopeStorage`, `IDbContextOutbox`, `Enroll`, `SaveChangesAndFlushMessagesAsync`, `MultiFlushMode`. *(Lab 29; kiểm tra 2026-12-16)*
- [Wolverine — Using Rabbit MQ](https://wolverinefx.net/guide/messaging/transports/rabbitmq/) — 2 connection (listen/send), `AutoProvision`, cluster. *(Lab 29; kiểm tra 2026-12-16)*
- [Wolverine — Error Handling](https://wolverinefx.net/guide/handlers/error-handling.html) — retry, cooldown, requeue, schedule, error queue, pause listener. *(Lab 29; kiểm tra 2026-12-16)*
- [Wolverine — Test Automation Support](https://wolverinefx.net/guide/testing.html) — tracked session, timeout, chờ dead-letter. *(Lab 29; kiểm tra 2026-12-16)*
- ⭐ [RabbitMQ — AMQP 0-9-1 Model Explained](https://www.rabbitmq.com/tutorials/amqp-concepts) — exchange/queue/binding, 4 loại exchange, ack và redelivery. *(Lab 29; kiểm tra 2026-12-16)*
- [RabbitMQ — Consumer Acknowledgements and Publisher Confirms](https://www.rabbitmq.com/docs/confirms) — auto-ack không an toàn, prefetch, confirms. *(Lab 29; kiểm tra 2026-12-16)*
- [RabbitMQ — Dead Letter Exchanges](https://www.rabbitmq.com/docs/dlx) — 4 nguyên nhân dead-letter, header `x-death`. *(Lab 29; kiểm tra 2026-12-16)*
- [MassTransit v9 announcement](https://masstransit.io/introduction/v9-announcement) — vì sao lab không dùng MassTransit v9. *(Lab 29)*
- ⭐ [Anti-corruption Layer pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer) — Evans; khi nào dùng/không dùng; độ trễ + thêm thứ phải vận hành; ACL tạm thời hay lâu dài; validate input ở ranh giới tin cậy. *(Lab 04, 30; kiểm tra 2026-12-17)*
- ⭐ [Gateway — Martin Fowler](https://martinfowler.com/articles/gateway-pattern.html) — chỉ chứa logic dịch; Gateway (client viết cho mình) vs Facade (provider viết) vs Adapter; Conformist vs ACL; stub để test. *(Lab 30; kiểm tra 2026-12-17)*
- [Receive Stripe events in your webhook endpoint — Stripe Docs](https://docs.stripe.com/webhooks) — xác thực chữ ký, retry tới 3 ngày, event trùng, không đảm bảo thứ tự, trả 2xx nhanh. *(Lab 30; kiểm tra 2026-12-17)*
- [Use the IHttpClientFactory — .NET](https://learn.microsoft.com/en-us/dotnet/core/extensions/httpclient-factory) — typed client transient, handler lifetime 2 phút, socket exhaustion/DNS, typed client bị giam trong singleton. *(Lab 30; kiểm tra 2026-12-17)*
- [CryptographicOperations.FixedTimeEquals — .NET API](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.cryptographicoperations.fixedtimeequals) — so sánh MAC không lộ thời gian. *(Lab 30; kiểm tra 2026-12-17)*
- ⭐ [Saga design pattern (Azure)](https://learn.microsoft.com/en-us/azure/architecture/patterns/saga) — compensable / pivot / retryable; choreography vs orchestration (ưu, nhược); lost update, dirty read, fuzzy read và countermeasure (semantic lock, commutative update, pessimistic view, reread value, version file). *(Lab 31; kiểm tra 2026-12-17)*
- ⭐ [Compensating Transaction pattern (Azure)](https://learn.microsoft.com/en-us/azure/architecture/patterns/compensating-transaction) — không phải rollback (có thay đổi đồng thời); bước bù trừ idempotent, ghi tiến độ; thứ tự không nhất thiết đảo ngược; timeout, retry trước khi bù trừ; điểm không quay lại; con người tham gia. *(Lab 31; kiểm tra 2026-12-17)*
- [Pattern: Saga (microservices.io, Chris Richardson)](https://microservices.io/patterns/data/saga.html) — 2PC không phải lựa chọn; hai kiểu phối hợp; thiếu rollback tự động + thiếu isolation; cập nhật DB + publish message nguyên tử. *(Lab 31; kiểm tra 2026-12-17)*
- [Wolverine — Sagas](https://wolverinefx.net/guide/durability/sagas.html) — viết cho 7.x; với 6.68.4 đã kiểm tra bằng XML doc: `Saga`, `MarkCompleted`, `TimeoutMessage`, `[SagaIdentityFrom]`, `AddSagaType`; thứ tự tìm identity; `NotFound`; không `InvokeAsync` cùng saga trong handler; lightweight storage + `SagaConcurrencyException`. *(Lab 31; kiểm tra 2026-12-17)*
- [Life Beyond Distributed Transactions: An Implementation Primer](https://www.jimmybogard.com/life-beyond-transactions-implementation-primer/) — Jimmy Bogard (2018), bài 1/9: lưu ý định gửi cùng entity (Pat Helland). *(Lab 28, 31; kiểm tra 2026-12-17)*

## Advanced (Module 5)

- ⭐ [Event Sourcing](https://martinfowler.com/eaaDev/EventSourcing.html) — Fowler (2005, bản nháp): Complete Rebuild, Temporal Query, Event Replay; event dạng chênh lệch dễ đảo ngược; gateway tắt khi replay; snapshot là tối ưu. *(Lab 32; kiểm tra 2026-12-19)*
- ⭐ [Event Sourcing pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/event-sourcing) — Azure (cập nhật 2026-09): append-only system of record, stream mỗi entity, rehydration, optimistic concurrency, handler idempotent, versioning (tolerant deserialization, upcasting, migrate tại chỗ là cuối cùng), snapshot mỗi N event, crypto-shredding, Kafka không thay event store. *(Lab 32, 33; kiểm tra 2026-12-19)*
- [Marten as Event Store](https://martendb.io/events/) — tài liệu hiện là v10.x; event/stream/projection inline-async-live; event type public, round-trip qua serializer; Marten 9 đổi append mode mặc định sang `QuickWithServerTimestamps`. *(Lab 32, 33; kiểm tra 2026-12-19)*
- [Appending Events — Marten](https://martendb.io/events/appending.html) — `expectedVersion` = version **sau** khi append; `EventStreamUnexpectedMaxEventIdException` (một `JasperFx.ConcurrencyException`); `AppendOptimistic`, `AppendExclusive`, `FetchForWriting` (khuyên dùng cho command handler). *(Lab 32; kiểm tra 2026-12-19)*
- [Events Versioning — Marten](https://martendb.io/events/versioning.html) — `mt_dotnet_type` + cột `type`; tên mặc định snake_case; `MapEventType`, `MapEventTypeWithSchemaVersion<T>(n)`; upcasting CLR hoặc JSON (`JsonDocument`); "đừng đổi dữ liệu quá khứ, hãy bù trừ". *(Lab 32; kiểm tra 2026-12-19)*
- [Live Aggregation — Marten](https://martendb.io/events/projections/live-aggregates.html) — `AggregateStreamAsync` (version/timestamp = time travel), bắt đầu từ state có sẵn + `fromVersion`, snapshot theo khoảng. *(Lab 32; kiểm tra 2026-12-19)*
- [Single Stream Projections and Snapshots — Marten](https://martendb.io/events/projections/single-stream-projections.html) — `Snapshot<T>(SnapshotLifecycle.Inline|Async)`, `Apply`/`Create` phải public. *(Lab 32, 33; kiểm tra 2026-12-19)*
- ⭐ [Projections — Marten](https://martendb.io/events/projections/) — lifecycle Live / Inline / Async; inline cùng unit of work, async = eventual consistency; CQRS và ES không bắt buộc đi cùng; inline ở append mode "Quick" thiếu `Version`/`Sequence`. *(Lab 33; kiểm tra 2026-12-19)*
- ⭐ [Async Projections Daemon — Marten](https://martendb.io/events/projections/async-daemon.html) — `IHostedService`, tắt mặc định; `AddAsyncDaemon(DaemonMode.Solo | HotCold)`; shard, high water mark; HotCold = failover bằng advisory lock, không chia tải. *(Lab 33; kiểm tra 2026-12-19)*
- [Rebuilding Projections — Marten](https://martendb.io/events/projections/rebuilding.html) — `BuildProjectionDaemonAsync` + `RebuildProjectionAsync(name)`; huỷ giữa chừng vẫn nhất quán, rebuild lại reset trước; blue/green bằng `Version`; `RebuildSingleStreamAsync`. *(Lab 33; kiểm tra 2026-12-19)*
- ⭐ [Asynchronous Request-Reply pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/async-request-reply) — Azure: validate → 400 ngay; 202 + `Location` + `Retry-After`; status 200 khi đang chạy, 303 khi xong; `Idempotency-Key`. *(Lab 33; kiểm tra 2026-12-19)*
- [Host ASP.NET Core SignalR in background services](https://learn.microsoft.com/en-us/aspnet/core/signalr/background-services?view=aspnetcore-10.0) — `BackgroundService` + `IHubContext<THub, TClient>`. *(Lab 33; kiểm tra 2026-12-26)*
- [SignalR HubContext](https://learn.microsoft.com/en-us/aspnet/core/signalr/hubcontext?view=aspnetcore-10.0) — gửi từ ngoài hub; không có `Caller`/`Others`/`ConnectionId`. *(Lab 33; kiểm tra 2026-12-26)*
- [SignalR JavaScript client](https://learn.microsoft.com/en-us/aspnet/core/signalr/javascript-client?view=aspnetcore-10.0) — `withAutomaticReconnect` (0, 2, 10, 30 s), không thử lại `start()` đầu. *(Lab 33; kiểm tra 2026-12-26)*
- [SignalR production hosting and scaling](https://learn.microsoft.com/en-us/aspnet/core/signalr/scale?view=aspnetcore-10.0) — sticky session, Redis backplane, Azure SignalR Service, giới hạn TCP. *(Lab 33; kiểm tra 2026-12-26)*
- ⭐ [Strangler Fig Application](https://martinfowler.com/bliki/StranglerFigApplication.html) — Fowler (2024): like-for-like thường thất bại; bắt đầu nhỏ, bên trên nhưng tách khỏi code cũ; seam; transitional architecture đáng chi phí; 4 hoạt động (Cartwright, Horn, Lewis). *(Lab 34; kiểm tra 2026-12-19)*
- ⭐ [Strangler Fig pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/strangler-fig) — Azure (cập nhật 2026-11): façade, 4 giai đoạn, ACL, façade không thành single point of failure, khi nào không dùng, ETL + CDC, validate trước cutover. *(Lab 34; kiểm tra 2026-12-19)*
- [Branch By Abstraction](https://martinfowler.com/bliki/BranchByAbstraction.html) — Fowler (2014): 4 bước, luôn build và release được, feature flag để so sánh hai bản. *(Lab 34; kiểm tra 2026-12-19)*
- [YARP Direct Forwarding](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/yarp/direct-forwarding) — Microsoft Learn (cập nhật 2026-12): `IHttpForwarder`, `AddHttpForwarder`, `MapForwarder`; không routing/LB/retry; `HttpMessageInvoker` vì HttpClient buffer; transformer mặc định; `ForwarderError`. *(Lab 34; kiểm tra 2026-12-19)*
- [Characterization Testing](https://michaelfeathers.silvrback.com/characterization-testing) — Michael Feathers (2016): mô tả hành vi thật, cách viết từng bước, phần khó nhất là cắt dependency. *(Lab 00, 34; kiểm tra 2026-12-19)*
- ⭐ [What is Aspire?](https://aspire.dev/get-started/what-is-aspire/) — orchestration + observability code-first, MIT; Aspire 17.0 (2026-11-17); `AddDotnetProject`, `aspire run`. *(Lab 35; kiểm tra 2026-12-19)*
- [What is the AppHost?](https://aspire.dev/get-started/app-host/) — `AddPostgres().AddDatabase()`, `WithReference`, `WaitFor`, `Build()`/`Run()`. *(Lab 35; kiểm tra 2026-12-19)*
- [C# Service Defaults](https://aspire.dev/get-started/csharp-service-defaults/) — OTel (metrics AspNetCore/HttpClient/Runtime), OTLP khi có `OTEL_EXPORTER_OTLP_ENDPOINT`, `/health` `/alive` chỉ Development, `AddStandardResilienceHandler` + service discovery mặc định trong template. *(Lab 35; kiểm tra 2026-12-19)*
- [Write your first test — Aspire](https://aspire.dev/testing/write-your-first-test/) — `DistributedApplicationTestingBuilder.CreateAsync<T>`, `CreateHttpClient`, `WaitForResourceHealthyAsync`, không mock DI (process riêng). *(Lab 35; kiểm tra 2026-12-19)*
- [What's new in Aspire 17.0](https://aspire.dev/whats-new/aspire-17/) — tối thiểu .NET 10; `Aspire.AppHost.Sdk` obsolete (ASPIRE012); `AddProject` obsolete → `AddDotnetProject` (Aspire.Hosting.Dotnet). *(Lab 35; kiểm tra 2026-12-19)*
- ⭐ [Build resilient HTTP apps](https://learn.microsoft.com/en-us/dotnet/core/resilience/http-resilience) — Microsoft Learn: standard handler (rate limiter, total 30s, retry 3, breaker 10%/100/30s/5s, attempt 10s), `AddResilienceHandler`, `DisableForUnsafeHttpMethods`. *(Lab 35; kiểm tra 2026-12-19)*
- ⭐ [Microservices](https://martinfowler.com/articles/microservices.html) — Lewis & Fowler (2014): 9 đặc điểm, smart endpoints & dumb pipes, decentralized data, design for failure. *(Lab 35; kiểm tra 2026-12-19)*
- ⭐ [Monolith First](https://martinfowler.com/bliki/MonolithFirst.html) — Fowler (2015): bắt đầu bằng monolith, MicroservicePremium, ranh giới khó vẽ trước. *(Lab 35; kiểm tra 2026-12-19)*
- ⭐ [What do you mean by "Event-Driven"?](https://martinfowler.com/articles/201701-event-driven.html) — Fowler (2017): Event Notification, Event-Carried State Transfer, Event Sourcing, CQRS; bẫy event là command trá hình. *(Lab 36; kiểm tra 2026-12-20)*
- [Integration Database](https://martinfowler.com/bliki/IntegrationDatabase.html) — Fowler (2004, sửa 2015): một DB nhiều ứng dụng, phải gộp các bounded context, coupling sâu → nên tránh. *(Lab 36; kiểm tra 2026-12-20)*
- [Parallel Change](https://martinfowler.com/bliki/ParallelChange.html) — Danilo Sato (2014): expand → migrate → contract; Kerievsky 2006; cần kỷ luật để làm nốt contract. *(Lab 36; kiểm tra 2026-12-20)*
- [Wolverine — Sticky Handler to Endpoint Assignments](https://wolverinefx.net/guide/handlers/sticky.html) — trước 7.0 các handler của một message type gộp làm một; `AddStickyHandler`, `[StickyHandler]`. Trang viết cho 7.x, lab dùng 6.68.4 (đã kiểm `MessageIdentity.IdAndDestination` bằng XML doc của 6.68.4). *(Lab 36; kiểm tra 2026-12-20)*
- ⭐ [DDD and bulk operations](https://enterprisecraftsmanship.com/posts/ddd-bulk-operations/) — Khorikov (2019): tuần tự / SQL thuần / Specification + Command; SQL thuần có lẽ vẫn hợp với đa số dự án. *(Lab 37; kiểm tra 2026-12-26)*
- ⭐ [Effective Aggregate Design — Reasons to Break the Rules](https://www.informit.com/articles/article.aspx?p=2020371&seqNum=6) — Vernon (2013): bốn lý do sửa nhiều aggregate trong một transaction; tạo hàng loạt là lý do đầu tiên. *(Lab 37; kiểm tra 2026-12-26)*
- ⭐ [EF Core — ExecuteUpdate and ExecuteDelete](https://learn.microsoft.com/en-us/ef/core/saving/execute-insert-update-delete) — bỏ qua change tracker, không tự kiểm concurrency, trả số row. *(Lab 37; kiểm tra 2026-12-26)*
- [EF Core — Efficient Updating](https://learn.microsoft.com/en-us/ef/core/performance/efficient-updating) — batching của `SaveChanges`, `MaxBatchSize`. *(Lab 37; kiểm tra 2026-12-26)*
- [Npgsql — COPY](https://www.npgsql.org/doc/copy.html) — binary import, phải `Complete`, nên ghi rõ `NpgsqlDbType`. *(Lab 37; kiểm tra 2026-12-26)*
- [PostgreSQL — Populating a Database](https://www.postgresql.org/docs/current/populate.html) — `COPY` gần như luôn nhanh hơn `INSERT`; index, FK, `ANALYZE`. *(Lab 37; kiểm tra 2026-12-26)*
- [PostgreSQL — COPY](https://www.postgresql.org/docs/current/sql-copy.html) — dừng ở lỗi đầu tiên, `ON_ERROR` chỉ cho text/csv, trigger và constraint vẫn chạy. *(Lab 37; kiểm tra 2026-12-26)*
- [PostgreSQL — Transaction Isolation](https://www.postgresql.org/docs/current/transaction-iso.html) — READ COMMITTED: chờ rồi đánh giá lại `WHERE`. *(Lab 37; kiểm tra 2026-12-26)*
- [EF Core — DbContext Lifetime](https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/) — một unit of work, vòng đời ngắn. *(Lab 37; kiểm tra 2026-12-26)*
- [Wolverine — Transactional Inbox and Outbox with EF Core](https://wolverinefx.net/guide/durability/efcore/outbox-and-inbox.html) — `MapWolverineEnvelopeStorage` để message đi chung batch. *(Lab 37; kiểm tra 2026-12-26)*
- [DDD/CQRS group — Bulk update in CQRS](https://groups.google.com/g/dddcqrs/c/yZ7CnXvrBdk) — thảo luận 2010–2011, không có đồng thuận. *(Lab 37; kiểm tra 2026-12-26)*
- [Milan Jovanović blog](https://milanjovanovic.tech/blog) — nhiều bài .NET + DDD/Clean Architecture ngắn gọn. *(tham khảo chung)*

## Link đã kiểm tra nhưng KHÔNG dùng (để khỏi kiểm lại)

- `jimmybogard.com/a-better-domain-events-pattern/` → 404 (dùng bản lostechies ở trên).
- `infoq.com/minibooks/domain-driven-design-quickly/` → 405 với client tự động (có thể mở bằng trình duyệt; chưa dùng).
