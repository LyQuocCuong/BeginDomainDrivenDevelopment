# PROGRESS — Trạng thái project

> Đọc file này đầu tiên mỗi session. Cập nhật sau mỗi lab hoặc mỗi quyết định mới.

## Trạng thái hiện tại

- **Giai đoạn:** dựng khung repo (CLAUDE.md, SPEC, resources) — 2026-12-09.
- **Bước tiếp theo:** tạo Jira Epic "DDD" + 37 story, trang Confluence cha "DDD"; soạn Module 0 (Lab 00–04).

## Bảng tiến độ

| Lab | Tên | Trạng thái |
|---|---|---|
| 00 | Big Ball of Mud — vì sao cần DDD | ⬜ |
| 01 | Ubiquitous Language | ⬜ |
| 02 | Event Storming | ⬜ |
| 03 | Subdomains & Bounded Contexts | ⬜ |
| 04 | Context Mapping | ⬜ |
| 05 | Clean Architecture skeleton | ⬜ |
| 06 | Value Objects | ⬜ |
| 07 | Entities & Identity | ⬜ |
| 08 | Aggregates & Invariants | ⬜ |
| 09 | Aggregate design rules | ⬜ |
| 10 | Domain Services | ⬜ |
| 11 | Factories | ⬜ |
| 12 | Domain Events | ⬜ |
| 13 | Errors & Result pattern | ⬜ |
| 14 | CQRS & use cases | ⬜ |
| 15 | Pipeline behaviors | ⬜ |
| 16 | Repository & UoW với EF Core | ⬜ |
| 17 | Read side queries | ⬜ |
| 18 | Optimistic concurrency | ⬜ |
| 19 | API layer | ⬜ |
| 20 | Testing strategy | ⬜ |
| 21 | State Pattern vs State Machine | ⬜ |
| 22 | Strategy & Smart Enum | ⬜ |
| 23 | Specification + Composite | ⬜ |
| 24 | Chain of Responsibility (promotions) | ⬜ |
| 25 | Decorator (cross-cutting) | ⬜ |
| 26 | Policy & Double Dispatch | ⬜ |
| 27 | Modular Monolith | ⬜ |
| 28 | Outbox & Integration Events | ⬜ |
| 29 | Messaging với RabbitMQ (Wolverine) | ⬜ |
| 30 | Anti-Corruption Layer | ⬜ |
| 31 | Saga / Process Manager | ⬜ |
| 32 | Event Sourcing (Marten) | ⬜ |
| 33 | Projections & eventual consistency | ⬜ |
| 34 | Strangler Fig — refactor legacy | ⬜ |
| 35 | Tách microservice + Aspire | ⬜ |
| 36 | Capstone: Promotions & Loyalty | ⬜ |

Ký hiệu: ⬜ chưa làm · 🟨 đã soạn (solution build/test xanh), chờ người học · ✅ người học đã học xong.

## Atlassian

- Site: `henryit.atlassian.net` · cloudId `92c1001b-bcfa-49c1-ba09-80f0d1ce60ac`
- Jira project `TECH` · Epic "DDD": _(chưa tạo)_
- Confluence space `TECH` (id `6750210`) · trang cha "DDD": _(chưa tạo)_

## Phiên bản package (kiểm tra 2026-12-09, bản stable tương thích net10.0)

| Package | Version |
|---|---|
| .NET SDK (global.json) | 10.0.100, rollForward latestFeature (máy: 10.0.400) |
| Microsoft.EntityFrameworkCore / .Sqlite / .Design | 10.0.16 |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 |
| Microsoft.AspNetCore.Mvc.Testing / OpenApi | 10.0.16 |
| xunit.v3 | 4.0.4 |
| xunit.runner.visualstudio | 4.0.2 |
| Microsoft.NET.Test.Sdk | 18.13.0 |
| Shouldly | 4.3.0 |
| NetArchTest.Rules | 1.3.2 |
| FluentValidation | 12.2.0 |
| Stateless | 5.21.0 |
| Ardalis.SmartEnum | 9.0.0 |
| Scrutor | 7.0.0 |
| Testcontainers.PostgreSQL | 4.17.0 |
| Marten | 9.64.0 |
| WolverineFx | 6.68.1 |

## Nhật ký quyết định

| Ngày | Quyết định |
|---|---|
| 2026-12-09 | Lộ trình 37 lab / 6 module được người học duyệt; thêm Module 3 "Design Patterns × DDD" theo yêu cầu (State vs State Machine…). |
| 2026-12-09 | Case ShopFlow (e-commerce). Jira Epic tên **"DDD"**. Commit + push `develop` sau mỗi phần. |
| 2026-12-09 | License: MediatR ≥ 13 và MassTransit v9 cần license key (thương mại) → không dùng trong code lab; tự viết dispatcher (Lab 14), dùng Wolverine + Marten (MIT). Nguồn: jimmybogard.com (MediatR community edition < $5M doanh thu), masstransit.io/introduction/v9-announcement. |
| 2026-12-09 | DB: Lab 00 legacy dùng SQLite (không cần Docker); từ Lab 16 dùng PostgreSQL trong Docker (Rancher Desktop của người học). |

## Việc còn mở

- [ ] Người học bật Docker daemon (Rancher Desktop) trước Lab 16.
