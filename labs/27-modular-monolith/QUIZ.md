# Lab 27 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Why did the Tech Lead reject `JOIN inventory.stock_items` in Ordering's checkout query, even though it works today?
A) It is slower than a method call
B) Ordering would depend on Inventory's table and column names: when Inventory changes its schema, Ordering breaks at runtime while Inventory's own tests stay green
C) PostgreSQL cannot join across schemas
D) EF Core cannot map keyless entities

<details><summary>Answer</summary>

**B.** 📖 🔍, 💥 scenario 2 (`42703: column s.OnHand does not exist`).
</details>

**A2.** In this lab, what is a "module"?
A) A NuGet package
B) A separate microservice
C) A technical layer such as Infrastructure
D) A business capability — in practice one Bounded Context — with its own projects, data and public contract, deployed together with the others

<details><summary>Answer</summary>

**D.** 📖 🔍 the Primer definition and the "three questions, three owners" table.
</details>

**A3.** What may another module reference from the Inventory module?
A) `ShopFlow.Inventory.Infrastructure`, to reuse its DbContext
B) Anything public
C) `ShopFlow.Inventory.Domain`, because the domain is the most stable part
D) `ShopFlow.Inventory.Contracts` only

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 2 and step 8 rule 1.
</details>

**A4.** Why do the contracts use `string Sku` and `decimal Amount` instead of the Shared Kernel's `Sku` and `Money`?
A) Value objects cannot be serialized
B) The Shared Kernel was deleted in this lab
C) A contract must be stable and drag no one's domain along: `*.Contracts` references no ShopFlow project, and each receiver translates into its own model (a small Anti-Corruption Layer)
D) Strings are faster

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 2, `ModuleBoundaryTests.Contracts_reference_no_ShopFlow_project`.
</details>

**A5.** Ordering asks `IInventoryModule.FindShortagesAsync` before placing the order. What does that check guarantee?
A) That Catalog prices are current
B) That the order is paid
C) That the stock is reserved
D) Nothing about overselling: it is advisory. The stock is only held a moment later, when Inventory handles `OrderPlacedIntegrationEvent`; two buyers of the last unit can both pass it

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 4, the note. The compensating flow comes in Lab 31 (Saga).
</details>

**A6.** What is the difference between `OrderPlaced` and `OrderPlacedIntegrationEvent`?
A) `OrderPlaced` is a domain event inside Ordering (domain types, ids only, free to change); `OrderPlacedIntegrationEvent` is part of Ordering's public contract (primitives, self-contained with the lines, an `EventId`, must stay compatible)
B) The integration event is raised by the aggregate
C) None, one is an alias
D) The domain event is published on the bus

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 5, 🎤 question 3.
</details>

**A7.** Who translates `OrderPlaced` into `OrderPlacedIntegrationEvent`?
A) `PublishOrderPlaced`, a domain-event handler in Ordering.Application that loads the order (for its lines) and publishes on `IIntegrationEventBus`
B) The `Order` aggregate
C) Inventory's handler
D) The Bootstrapper

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 5, `IntegrationEventPublishers.cs`.
</details>

**A8.** `InProcessIntegrationEventBus` runs each subscriber in a new DI scope and catches its exceptions. What follows?
A) All subscribers share Ordering's transaction
B) A failing subscriber rolls back the order
C) Each subscriber has its own DbContext and transaction; a failing subscriber does not fail the already-committed order — but its event is lost (only logged) until Lab 28 adds an Outbox
D) Exceptions crash the process

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 5, 🔭 `A_failing_subscriber_does_not_fail_the_order_already_committed`.
</details>

**A9.** Why does Inventory have its own `IInventoryUnitOfWork` instead of reusing Ordering's `IUnitOfWork`?
A) To make the tests faster
B) Generic interfaces cannot be shared
C) A module never commits another module's changes: no transaction spans two modules, each reacts in its own transaction
D) EF Core needs one interface per DbContext

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 3, 🧯 the shared-UoW row.
</details>

**A10.** `ReserveStockWhenOrderPlaced` first checks every line with `CanReserve`, then calls `Reserve`. Why not reserve line by line and stop at the first shortage?
A) With EF that works (nothing saved), but the in-memory fake has no rollback: objects already changed stay changed. Checking everything first makes all-or-nothing a rule of the code, not a feature of the storage
B) It would be slower
C) Line order is random
D) `Reserve` cannot fail

<details><summary>Answer</summary>

**A.** 📖 🔭 `A_reservation_is_all_or_nothing`.
</details>

**A11.** `StockItem.Reserve(orderId, qty)` is called twice for the same order. What happens?
A) Nothing more is held: a reservation is made at most once per order, so a duplicated event changes nothing
B) The first reservation is replaced
C) The quantity is held twice
D) An exception

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 3, `StockItemTests.The_same_order_is_reserved_only_once`.
</details>

**A12.** Why does Ordering keep its migrations history table in `public."__EFMigrationsHistory"` while Inventory's lives in `inventory`?
A) EF reads the history table before migrating; existing databases (Labs 16–26) recorded Ordering's migrations in `public`. Moving it would make EF re-run `InitialCreate` on existing tables. A new module has no such history
B) PostgreSQL allows only one history table per schema
C) Inventory has no migrations
D) Ordering is more important

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 6.
</details>

**A13.** How did the lab move Ordering's existing tables into the `ordering` schema?
A) A SQL script run by hand
B) A migration with `EnsureSchema("ordering")` + `RenameTable(..., newSchema: "ordering")` generated from `HasDefaultSchema("ordering")` — the data stays
C) A second DbContext copying rows
D) Drop and recreate the database

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 6 (verified on a Lab 26 database: 2 customers before, 2 after, in `ordering.Customers`).
</details>

**A14.** Which test turns red in 💥 scenario 1 (Ordering maps `inventory."StockItems"` as a keyless entity)?
A) `LayerDependencyTests.Domain_does_not_depend_on_frameworks`
B) No test: everything stays green
C) All the API tests
D) `ModuleBoundaryTests.A_module_DbContext_maps_only_its_own_tables_in_its_own_schema("Ordering")`

<details><summary>Answer</summary>

**D.** 📖 💥 scenario 1.
</details>

**A15.** Why is a compiled-reference check (`GetReferencedAssemblies`) used for the module-boundary rule?
A) It runs faster than unit tests
B) It is the only API NetArchTest offers
C) It checks the database
D) Everything builds into one process, so the compiler happily accepts `Ordering.Application` → `Inventory.Domain`; only a test stops it — and compiled references list only assemblies actually used

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 8, 💥 scenario 3.
</details>

**A16.** Why is Catalog a single project (`ShopFlow.Catalog`) plus `ShopFlow.Catalog.Contracts`, not four layers?
A) Four layers are forbidden in a modular monolith
B) Not every module needs four layers: Catalog is just a price list today. Outsiders only see its Contracts, so its inside can grow layers later without affecting anyone
C) Catalog is not a Bounded Context
D) To save build time

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 1, ⚖️ the "how many projects per module" table.
</details>

**A17.** What does the Bootstrapper do?
A) It hosts Inventory's DbContext
B) It composes the modules (`AddCatalogModule`, `AddInventoryModule`, `AddOrderingModule`), migrates each module's schema in Development and maps the endpoints — no business logic
C) It contains the business rules shared by all modules
D) It replaces the Dispatcher

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 7.
</details>

**A18.** Ordering's handler tests need Inventory. What do they use?
A) The real Inventory module with PostgreSQL
B) They skip the stock check
C) `FakeInventoryModule` from TestKit — a test double of Inventory's public contract `IInventoryModule`; only the composition tests (`ModuleCommunicationTests`) wire the real in-memory module
D) A mock of `StockItem`

<details><summary>Answer</summary>

**C.** 📖 `PlaceOrderHandlerTests`, `CheckoutCartHandlerTests`, `ModuleCommunicationTests`.
</details>

## Part B — From the 📚 links

**B1.** According to Kamil Grzybek, what is a "monolith"?
A) A system with one database table
B) Any system written in one language
C) A system with exactly one deployment unit — which says nothing about its quality or modularity
D) A system with poor modularity

<details><summary>Answer</summary>

**C.** 📖 [Modular Monolith: A Primer](https://www.kamilgrzybek.com/blog/posts/modular-monolith-primer).
</details>

**B2.** Which properties does the Primer require of a module?
A) Shared database, shared models
B) Small, fast, stateless
C) Independent, covering one business area, encapsulated, with a well-defined contract
D) One per technical layer

<details><summary>Answer</summary>

**C.** 📖 [Modular Monolith: A Primer](https://www.kamilgrzybek.com/blog/posts/modular-monolith-primer).
</details>

**B3.** The Primer says a module's contract can take which forms?
A) A facade for synchronous calls, or a published event for asynchronous communication
B) Only REST endpoints
C) Only shared DTO libraries
D) Only database views

<details><summary>Answer</summary>

**A.** 📖 [Modular Monolith: A Primer](https://www.kamilgrzybek.com/blog/posts/modular-monolith-primer).
</details>

**B4.** By which three criteria does "Integration Styles" compare the styles?
A) Lines of code, tests, coverage
B) Latency, throughput, availability
C) Cost, speed, security
D) Coupling, complexity, and data timeliness

<details><summary>Answer</summary>

**D.** 📖 [Modular Monolith: Integration Styles](https://www.kamilgrzybek.com/blog/posts/modular-monolith-integration-styles).
</details>

**B5.** What does Grzybek say about "Shared Database Data"?
A) It is the simplest and most common style in monoliths, with very high coupling: a database change in one module can break another
B) It has the lowest coupling
C) It is forbidden by EF Core
D) It is the same as messaging

<details><summary>Answer</summary>

**A.** 📖 [Integration Styles](https://www.kamilgrzybek.com/blog/posts/modular-monolith-integration-styles).
</details>

**B6.** Which heuristic does Grzybek give for a complex system where modularity matters?
A) Never integrate modules
B) Always Shared Database Data
C) Messaging when autonomy / eventual consistency is acceptable, Direct Call when strong consistency is needed — and mixing them is fine
D) Always File Transfer

<details><summary>Answer</summary>

**C.** 📖 [Integration Styles](https://www.kamilgrzybek.com/blog/posts/modular-monolith-integration-styles). The lab mixes both.
</details>

**B7.** Why should integration events be as small as possible?
A) Small events are faster to serialize
B) Brokers reject large messages
C) They are part of the module's public contract (unlike local domain events) — avoid "fat events"
D) EF Core cannot store large events

<details><summary>Answer</summary>

**C.** 📖 [Integration Styles](https://www.kamilgrzybek.com/blog/posts/modular-monolith-integration-styles).
</details>

**B8.** How do modules communicate in kgrzybek/modular-monolith-with-ddd?
A) Through HTTP
B) Direct method calls through facades
C) Only asynchronously through an event bus (direct calls between modules are not allowed); modules depend only on other modules' IntegrationEvents assembly
D) Through a shared database

<details><summary>Answer</summary>

**C.** 📖 [kgrzybek/modular-monolith-with-ddd](https://github.com/kgrzybek/modular-monolith-with-ddd) — stricter than this lab, which also allows direct calls.
</details>

**B9.** In that repository, how is each module's data kept?
A) One table per module in a shared schema
B) In the API host's database
C) In its own schema; shared data is not allowed, so a module's data could later move to a separate database
D) In memory only

<details><summary>Answer</summary>

**C.** 📖 [kgrzybek/modular-monolith-with-ddd](https://github.com/kgrzybek/modular-monolith-with-ddd).
</details>

**B10.** According to Milan Jovanović, what does it suggest when two modules are very "chatty"?
A) The boundaries are probably wrong — consider merging the modules
B) They need a faster bus
C) They should share a database
D) They should become microservices

<details><summary>Answer</summary>

**A.** 📖 [What Is a Modular Monolith?](https://www.milanjovanovic.tech/blog/what-is-a-modular-monolith).
</details>

**B11.** Why does Martin Fowler recommend "Monolith First"?
A) Microservices are deprecated
B) Cloud costs
C) Almost all successful microservice stories started as a monolith; good stable boundaries are hard to see at the start and refactoring across services is much harder — and the monolith should still be modular, also in how data is stored
D) Monoliths scale better

<details><summary>Answer</summary>

**C.** 📖 [Monolith First](https://martinfowler.com/bliki/MonolithFirst.html).
</details>

**B12.** Which EF Core API changes the name/schema of the migrations history table, and what is the documented warning?
A) `MigrationsHistoryTable(name, schema)` in the provider options; if you change it after migrations were applied, you must update the existing table yourself
B) `HasDefaultSchema`; it also moves the history table
C) `ExcludeFromMigrations`; no warning
D) `ToTable`; it renames automatically

<details><summary>Answer</summary>

**A.** 📖 [Custom Migrations History Table](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/history-table). Related: [Entity Types — table schema / ExcludeFromMigrations](https://learn.microsoft.com/en-us/ef/core/modeling/entity-types).
</details>
