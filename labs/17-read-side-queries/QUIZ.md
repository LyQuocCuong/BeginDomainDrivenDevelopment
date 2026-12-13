# Lab 17 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Why shouldn't queries go through repositories/aggregates?
A) Repositories are slow
B) Aggregates exist to protect invariants when things change; reading only needs a projection shaped like the screen
C) EF does not allow it
D) Repositories have no read methods

<details><summary>Answer</summary>

**B.** 📖 🔍 *Writing and reading have different needs*.
</details>

**A2.** Which layer does `IOrderReadModel` live in?
A) Domain
B) Api
C) Application — it speaks in DTOs, and Infrastructure implements it
D) Test

<details><summary>Answer</summary>

**C.** 📖 🔍 *The read model is a port*.
</details>

**A3.** How many SQL commands does one list page cost in the solution?
A) 1
B) 2 — a `COUNT` + one `SELECT … LIMIT`
C) 1 + the number of rows
D) It depends on pageSize

<details><summary>Answer</summary>

**B.** Test `A_page_costs_two_SQL_commands_whatever_its_size`.
</details>

**A4.** What problem does "reusing the repository" in Break & Fix cause?
A) N+1: 1 query for the ids + N queries loading each order, reading the whole jsonb Lines, tracking every aggregate
B) Wrong results
C) No problem
D) A compile error

<details><summary>Answer</summary>

**A.** 📖 💥 — 3 tests turn red.
</details>

**A5.** Which test catches reading unnecessary columns?
A) `Reading_tracks_nothing`
B) `Newer_orders_come_first`
C) `The_list_reads_only_the_columns_it_shows`
D) `Query_handlers_never_use_repositories`

<details><summary>Answer</summary>

**C.** It checks the SQL does not contain `"Lines"`.
</details>

**A6.** How can a test count the SQL commands?
A) Reading the log with a regex
B) `SqlRecorder` — a `DbCommandInterceptor` that records every CommandText
C) Asking PostgreSQL
D) A stopwatch

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 3*.
</details>

**A7.** Why not write `o.Id.Value` in the `Select` before `ToListAsync`?
A) It is slow
B) Wrong type
C) EF cannot translate a member of a property with a value converter into SQL
D) No reason

<details><summary>Answer</summary>

**C.** Select `o.Id` and unwrap it in memory. 📖 🔍 *Value objects and LINQ*.
</details>

**A8.** Can `o.Price!.Subtotal.Amount` be translated to SQL?
A) Yes — complex type members are real columns (`SubtotalAmount`)
B) No
C) Only with JSON
D) Only when tracking

<details><summary>Answer</summary>

**A.** 📖 🔍.
</details>

**A9.** Why cast the price parts to `(decimal?)` in the projection?
A) For looks
B) A draft order has no quote → the columns are NULL
C) PostgreSQL requires it
D) For rounding

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 2*; 🧯.
</details>

**A10.** What is the list sorted by?
A) E-mail
B) It is not sorted
C) Random
D) `Id` descending (Guid v7, increasing over time)

<details><summary>Answer</summary>

**D.** 📖 🔍 *Safe pagination*.
</details>

**A11.** What about two orders created in the same millisecond?
A) A duplicate-key error
B) Their relative order is arbitrary but stable — paging still has no duplicates or gaps
C) One order is lost
D) Always in creation order

<details><summary>Answer</summary>

**B.** Test `Walking_the_pages_returns_every_order_exactly_once`.
</details>

**A12.** Where is `pageSize=100000` handled?
A) The database
B) The controller
C) `ListOrdersQueryValidator` → 400 `validation.failed` before touching the DB
D) It is not handled

<details><summary>Answer</summary>

**C.** 📖 🛠️ *Step 1*.
</details>

**A13.** Why does `ListOrdersQuery` return `Result<PagedResult<…>>` instead of a bare `PagedResult`?
A) So `ValidationBehavior` can return an error instead of throwing
B) EF requires it
C) Nicer JSON
D) No reason

<details><summary>Answer</summary>

**A.** See Lab 15. 📖 🛠️ *Step 1*.
</details>

**A14.** What is Lab 17's new convention test?
A) `Repository_ports_have_no_save_method`
B) `Query_handlers_never_use_repositories`
C) `Every_command_has_an_input_validator`
D) `Domain_does_not_depend_on_frameworks`

<details><summary>Answer</summary>

**B.** 📖 🔍.
</details>

**A15.** How does the order detail screen (`GetByIdAsync`) read?
A) Through the repository, with tracking
B) A projection without lines
C) It does not read
D) It reads the whole row (it needs everything) but `AsNoTracking`, through the read model

<details><summary>Answer</summary>

**D.** 📖 🛠️ *Step 3*.
</details>

**A16.** What is `PagedResult.TotalPages` for 25 orders with pageSize 10?
A) 2
B) 3
C) 25
D) 10

<details><summary>Answer</summary>

**B.** Test `Walking_the_pages_returns_every_order_exactly_once`.
</details>

**A17.** "Reuse the write model for reading, for DRY" — what does the lab conclude?
A) Always good
B) Mandatory in DDD
C) DRY in the wrong place: reading and writing have different needs
D) Only wrong with PostgreSQL

<details><summary>Answer</summary>

**C.** 📖 💥 step 4.
</details>

**A18.** Why does ShopFlow's back office choose offset pagination over keyset?
A) The screen needs to jump to a page number; keyset only does next/previous
B) Keyset does not run on PostgreSQL
C) Offset is always faster
D) EF does not support keyset

<details><summary>Answer</summary>

**A.** 📖 🔍 *Safe pagination*.
</details>

## Part B — From the 📚 links

**B1.** According to Microsoft's *CQRS reads*, why are eShop's queries separated from the DDD model?
A) Query and transaction needs are "drastically different"; queries are idempotent, so they can be kept apart from domain
rules
B) To use NoSQL
C) Because of EF limits
D) For security

<details><summary>Answer</summary>

**A.** 📖 [CQRS reads](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/cqrs-microservice-reads).
</details>

**B2.** Same article: may a query's ViewModel ignore aggregate boundaries?
A) Never
B) Only with Dapper
C) Yes — it can join data from several tables and several aggregates
D) Only within one aggregate

<details><summary>Answer</summary>

**C.** 📖 [CQRS reads](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/cqrs-microservice-reads) — *Use ViewModels specifically made for client apps*.
</details>

**B3.** Same article: what is the conclusion on dynamic ViewModels versus predefined DTOs?
A) Dynamic is better for public APIs
B) Predefined DTOs are better for public, long-lived APIs; the eShop team started with dynamic and refactored to DTOs
C) They are the same
D) Only use dynamic

<details><summary>Answer</summary>

**B.** 📖 [CQRS reads](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/cqrs-microservice-reads) — *Dynamic versus static ViewModels*.
</details>

**B4.** Same article: which tool does eShop use for queries?
A) Only stored procedures
B) GraphQL
C) OData
D) Dapper (a micro ORM); the article also says EF Core or ADO.NET can be used

<details><summary>Answer</summary>

**D.** 📖 [CQRS reads](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/cqrs-microservice-reads) — *Use Dapper as a micro ORM*.
</details>

**B5.** According to *Tracking vs. No-Tracking*, are queries returning entity types tracked by default?
A) Yes — tracking is the default
B) No
C) Only with Include
D) Only on SQL Server

<details><summary>Answer</summary>

**A.** 📖 [Tracking](https://learn.microsoft.com/en-us/ef/core/querying/tracking).
</details>

**B6.** Same page: is the projection `new { Id = b.BlogId, b.Url }` tracked?
A) Yes
B) No — the result contains no entity type, so nothing is tracked
C) Only Url
D) It depends on the provider

<details><summary>Answer</summary>

**B.** 📖 [Tracking](https://learn.microsoft.com/en-us/ef/core/querying/tracking) — *Tracking and custom projections*.
</details>

**B7.** Same page: how does `AsNoTrackingWithIdentityResolution()` differ from `AsNoTracking()`?
A) No difference
B) It tracks into the context
C) Still no tracking, but it returns the same instance for the same entity (using a stand-alone change tracker)
D) Only for keyless entities

<details><summary>Answer</summary>

**C.** 📖 [Tracking](https://learn.microsoft.com/en-us/ef/core/querying/tracking) — *Identity resolution*.
</details>

**B8.** According to *EF Core — Pagination*, what is the most important warning about ordering?
A) Always sort by name
B) No sorting needed
C) Only sort with keyset
D) Whatever the pagination method, the ordering must be fully unique — the DB does not order by itself, not even by
primary key

<details><summary>Answer</summary>

**D.** 📖 [Pagination](https://learn.microsoft.com/en-us/ef/core/querying/pagination).
</details>

**B9.** Same page: what are the drawbacks of offset pagination?
A) The DB still processes the skipped rows (load grows with the number skipped), and concurrent changes can cause
duplicates/gaps
B) You cannot jump to a page
C) Not supported in EF
D) It needs a special index

<details><summary>Answer</summary>

**A.** 📖 [Pagination](https://learn.microsoft.com/en-us/ef/core/querying/pagination) — *Offset pagination*.
</details>

**B10.** Same page: what is the limitation of keyset pagination?
A) It is slow
B) No random access (jumping to any page)
C) It cannot use indexes
D) It is heavily affected by concurrent changes

<details><summary>Answer</summary>

**B.** 📖 [Pagination](https://learn.microsoft.com/en-us/ef/core/querying/pagination) — *Keyset pagination*.
</details>

**B11.** According to *Efficient querying*, what problem does lazy loading cause and what should you do?
A) No problem
B) It uses memory; turn off tracking
C) N+1 — avoid it, use eager loading (`Include`) or projections
D) Wrong data; use raw SQL

<details><summary>Answer</summary>

**C.** 📖 [Efficient querying](https://learn.microsoft.com/en-us/ef/core/performance/efficient-querying) — *Beware of lazy loading*.
</details>

**B12.** Same page: why do performance problems often only show up in production?
A) Production uses a different DB
B) Test databases usually hold very little data
C) Logging is off
D) Because of Docker

<details><summary>Answer</summary>

**B.** That is why the lab counts SQL commands instead of measuring time. 📖 [Efficient querying](https://learn.microsoft.com/en-us/ef/core/performance/efficient-querying) — *Limit the resultset size*.
</details>
