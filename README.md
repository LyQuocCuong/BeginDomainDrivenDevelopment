# BeginDDD — Học Domain-Driven Design + Clean Architecture với .NET 10 qua 38 labs

Giáo trình thực hành **Domain-Driven Design (DDD)** từ cơ bản đến nâng cao, kết hợp **Clean Architecture** trên **.NET 10**.
Mọi lab xoay quanh một công ty thương mại điện tử giả định: **ShopFlow**. Mỗi lab là **một ticket thật** mà người làm
DDD hay gặp: bán quá tồn kho, tổng tiền lệch, đơn hàng nhiều trạng thái, khuyến mãi chồng nhau, mất event giữa các
service, kế toán đòi audit…

## Cách học một lab

1. Đọc **🎫 Ticket** → tự nghĩ cách giải trước khi đọc tiếp.
2. Đọc **🔍 Vì sao** (lý thuyết vừa đủ) → làm **🛠️ Giải quyết** trên `start/` (tìm `TODO Lab NN`, làm cho test xanh).
3. So với `solution/`. Làm **💥 Break & Fix** để thấy hậu quả khi làm sai.
4. Đọc trang **Confluence** của module (giảng giải chi tiết, tiếng Anh) và các link **📚 Đọc thêm** (⭐ trước).
5. Làm **🧠 QUIZ.md** (30 câu, đạt ≥ 25/30) và luyện nói **🎤 Góc phỏng vấn**.
6. Cập nhật trạng thái Story trên Jira (Epic **DDD**).

```powershell
cd labs/06-value-objects/start
dotnet test
```

## Lộ trình

| Module | Labs | Nội dung |
|---|---|---|
| **0 — Vì sao DDD & Strategic Design** | 00–04 | Big Ball of Mud, Ubiquitous Language, Event Storming, Subdomain & Bounded Context, Context Mapping |
| **1 — Tactical Design (Domain layer)** | 05–13 | Clean Architecture skeleton, Value Object, Entity, Aggregate, quy tắc thiết kế Aggregate, Domain Service, Factory, Domain Event, Result pattern |
| **2 — Application & Infrastructure** | 14–20 | CQRS & use case, pipeline behaviors, Repository + UoW (EF Core), read side, optimistic concurrency, API layer, chiến lược test |
| **3 — Design Patterns × DDD** | 21–26 | State Pattern vs State Machine, Strategy & Smart Enum, Specification + Composite, Chain of Responsibility, Decorator, Policy & Double Dispatch |
| **4 — Tích hợp giữa các Bounded Context** | 27–31 | Modular Monolith, Outbox & Integration Event, RabbitMQ (Wolverine), Anti-Corruption Layer, Saga |
| **5 — Nâng cao** | 32–37 | Event Sourcing (Marten), Projections, Strangler Fig, tách microservice + Aspire, Capstone, Bulk operations |

Danh sách chi tiết từng lab: [`docs/SPEC.md`](docs/SPEC.md) §8 · Tiến độ: [`docs/PROGRESS.md`](docs/PROGRESS.md) ·
Link tham khảo: [`docs/resources.md`](docs/resources.md) · Thuật ngữ: [`docs/glossary.md`](docs/glossary.md).

## Yêu cầu

- **.NET SDK 10** (repo pin bằng `global.json`), IDE: Visual Studio / Rider / VS Code + C# Dev Kit.
- **Docker** (Rancher Desktop / Docker Desktop) từ **Lab 16** (PostgreSQL), Lab 29+ thêm RabbitMQ.
- Lab 00–15 không cần Docker.

## Sách nên đọc song song

*Learning Domain-Driven Design* (Vlad Khononov) cho người mới → *Domain-Driven Design Distilled* (Vaughn Vernon) →
*Implementing DDD* (Vernon) → *Domain-Driven Design* (Eric Evans) · *Clean Architecture* (Robert C. Martin).
