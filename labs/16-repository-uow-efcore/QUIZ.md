# Lab 16 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** How many repositories does ShopFlow have for the Order aggregate?
A) One for Order, one for OrderLine
B) One per table
C) One — for the aggregate root `Order`
D) None, it uses the DbContext directly

<details><summary>Answer</summary>

**C.** 📖 🔍 *Repository ≠ Unit of Work*.
</details>

**A2.** After Lab 16, who commits changes to the DB?
A) Each repository
B) `IUnitOfWork.SaveChangesAsync`
C) The Domain
D) The controller

<details><summary>Answer</summary>

**B.** 📖 🔍.
</details>

**A3.** Why is `SaveChangesAsync` removed from the repository ports?
A) A use case may touch several aggregates; committing must be one decision for the whole request, in one transaction
B) EF does not support it
C) Shorter code
D) Repositories are read-only

<details><summary>Answer</summary>

**A.** Test `Repository_ports_have_no_save_method`. 📖 🔍.
</details>

**A4.** How is `OrderId` persisted?
A) Owned entity
B) Complex type
C) JSON
D) A value converter: `id.Value` ↔ `new OrderId(value)`

<details><summary>Answer</summary>

**D.** 📖 🔍 the *Persistence ignorance* table.
</details>

**A5.** Why does the `Sku` converter call `new Sku(value)` when reading?
A) It is faster
B) EF requires it
C) Corrupt data in the DB throws an error instead of silently creating a wrong value object
D) To skip validation

<details><summary>Answer</summary>

**C.** 📖 🔍.
</details>

**A6.** How is `Money` mapped in the solution?
A) Owned entity (`OwnsOne`)
B) Complex type (`ComplexProperty`)
C) Its own table
D) A string column

<details><summary>Answer</summary>

**B.** 📖 🔍 *Complex type or owned entity?*
</details>

**A7.** Why does mapping `Money` as an owned entity fail when a line's quantity changes?
A) The new `OrderLine` (created with `with`) reuses the same `Money` instance; an owned entity has a hidden key, so EF
thinks it moved to another owner
B) The money is negative
C) A missing migration
D) Wrong currency

<details><summary>Answer</summary>

**A.** 📖 🔍.
</details>

**A8.** Where are `Order.Lines` stored?
A) An `OrderLines` table
B) They are not stored
C) A `jsonb` column `Lines` in the `Orders` table (a complex collection)
D) The `CartItems` table

<details><summary>Answer</summary>

**C.** 📖 🔍 the mapping table; 🔭.
</details>

**A9.** How is `Cart.Items` mapped differently from `Order.Lines`?
A) Identically
B) An owned collection in its own `CartItems` table
C) A value converter
D) Not stored

<details><summary>Answer</summary>

**B.** To compare the two approaches. 📖 🔍.
</details>

**A10.** What extra configuration does the optional `PriceQuote?` need?
A) `IsRequired()`
B) A mandatory separate table
C) `HasDiscriminator()` to tell "no quote" apart from a quote whose columns are null
D) Nothing

<details><summary>Answer</summary>

**C.** 📖 🧯.
</details>

**A11.** What are the two domain "concessions" to EF in the lab?
A) `public set` for Status and Price
B) A **private** parameterless constructor for `OrderLine` and `PriceQuote`
C) Adding `virtual`
D) A `[Key]` attribute

<details><summary>Answer</summary>

**B.** 📖 🔍.
</details>

**A12.** What does `EfUnitOfWork` do, in order?
A) Dispatch → commit
B) Commit → dispatch → pull
C) Only commit
D) Commit → pull the events of every tracked aggregate → dispatch

<details><summary>Answer</summary>

**D.** 📖 🔍 *Dispatch events after the commit*.
</details>

**A13.** Why pull the events **before** dispatching?
A) A handler may call `SaveChangesAsync` again; an event already pulled cannot be dispatched twice
B) It is faster
C) EF requires it
D) To save the events

<details><summary>Answer</summary>

**A.** 📖 🔍; test `Events_of_every_saved_aggregate_are_dispatched_after_the_commit`.
</details>

**A14.** What happens when the commit fails on a duplicate e-mail (unique index)?
A) The order is still saved
B) No event is dispatched, and the order in the same transaction is not saved either
C) The e-mail is still sent
D) Only the customer is dropped

<details><summary>Answer</summary>

**B.** Test `When_the_commit_fails_nothing_is_dispatched_and_nothing_is_stored`.
</details>

**A15.** What has to change in the Domain/Application to switch from in-memory to PostgreSQL?
A) Every handler
B) Every aggregate
C) Nothing — only `AddInfrastructure(connectionString)` picks a different adapter
D) The controllers

<details><summary>Answer</summary>

**C.** 📖 🛠️ *Step 4*.
</details>

**A16.** Why do the persistence tests load with **a different DbContext** from the one that saved?
A) For speed
B) The first DbContext tracks the object and would return that same object; only a new context proves the data went to the
DB and came back
C) EF requires it
D) No reason

<details><summary>Answer</summary>

**B.** The comment in `OrderPersistenceTests`.
</details>

**A17.** Break & Fix: adding `public set` to `Order.Status` turns which test red?
A) `Order_state_can_only_change_through_its_methods`
B) The migration test
C) The pipeline test
D) No test

<details><summary>Answer</summary>

**A.** 📖 💥.
</details>

**A18.** Why do Lab 16's tests run a real PostgreSQL instead of in-memory?
A) xUnit requires it
B) In-memory is faster
C) Mapping errors, constraints, LINQ→SQL translation and transactions only show up on a real DB
D) No reason

<details><summary>Answer</summary>

**C.** The `PostgresFixture` comment; `InMemoryUnitOfWork` has no transaction.
</details>

## Part B — From the 📚 links

**B1.** According to Microsoft (*Design the infrastructure persistence layer*), which patterns does the EF `DbContext`
implement?
A) Only Repository
B) Only Unit of Work
C) Both Repository and Unit of Work
D) Neither

<details><summary>Answer</summary>

**C.** 📖 [Design the infrastructure persistence layer](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design).
</details>

**B2.** Same article: what should you **not** do?
A) One repository per aggregate
B) Create a repository for each table in the DB
C) Put repository interfaces in the domain
D) Use a Unit of Work

<details><summary>Answer</summary>

**B.** 📖 [Design the infrastructure persistence layer](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design) — *Define one repository per aggregate*.
</details>

**B3.** Same article: must queries (which change no state) go through a repository?
A) Yes, always
B) No — they can take another path, for example CQRS queries with Dapper
C) Only through the DbContext
D) Only through stored procedures

<details><summary>Answer</summary>

**B.** Lab 17 does exactly this. 📖 [Design the infrastructure persistence layer](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design).
</details>

**B4.** According to *EF Core persistence layer*, why use `IReadOnlyCollection<T>` + a private `List<T>` field?
A) It is faster
B) EF only supports this type
C) A public `ICollection<T>` lets code outside the aggregate add/remove elements — against DDD recommendations
D) For JSON serialisation

<details><summary>Answer</summary>

**C.** 📖 [Implement the persistence layer with EF Core](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-implementation-entity-framework-core).
</details>

**B5.** Same article: why prefer the Fluent API over Data Annotations?
A) Annotations must sit on the entity class — more intrusive to the domain model; the Fluent API keeps entities clean
B) Annotations are slow
C) Annotations are no longer supported
D) The Fluent API is shorter

<details><summary>Answer</summary>

**A.** 📖 [Implement the persistence layer with EF Core](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-implementation-entity-framework-core) — *Data Annotations versus Fluent API*.
</details>

**B6.** Same article: what is the recommended DbContext lifetime?
A) Singleton
B) Transient
C) Scoped — the `AddDbContext` default; not Transient or Singleton
D) Any

<details><summary>Answer</summary>

**C.** 📖 [Implement the persistence layer with EF Core](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-implementation-entity-framework-core) — *DbContext and IUnitOfWork instance lifetime*.
</details>

**B7.** According to *EF Core — Complex types*, what is the main difference between a complex type and an owned type?
A) A complex type has a hidden key
B) An owned type cannot be saved
C) They are identical
D) A complex type has value semantics and no identity; an owned type has a hidden key and reference semantics

<details><summary>Answer</summary>

**D.** 📖 [Complex types](https://learn.microsoft.com/en-us/ef/core/modeling/complex-types) — *Complex types vs. owned entity types*.
</details>

**B8.** Same page: can **the same instance** be assigned to several properties?
A) Yes with a complex type; no with an owned type
B) Yes with an owned type
C) Never
D) Only with JSON

<details><summary>Answer</summary>

**A.** Exactly the bug the lab hit with `OrderLine`. 📖 [Complex types](https://learn.microsoft.com/en-us/ef/core/modeling/complex-types).
</details>

**B9.** Same page: how is a collection of complex types stored on a relational DB (EF Core 10)?
A) A separate table
B) One JSON column (`ToJson`)
C) Not supported
D) Several flat columns

<details><summary>Answer</summary>

**B.** 📖 [Complex types](https://learn.microsoft.com/en-us/ef/core/modeling/complex-types) — *Collections of complex types*.
</details>

**B10.** What does the same page recommend complex types to be?
A) Mutable, with public setters
B) Immutable (for example a `record`, replaced with `with`)
C) Keyed
D) Necessarily structs

<details><summary>Answer</summary>

**B.** 📖 [Complex types](https://learn.microsoft.com/en-us/ef/core/modeling/complex-types) — *Mutability*.
</details>

**B11.** According to *EF Core — Backing fields*, by default how does EF read/write when there is a backing field?
A) Always through the property
B) Through the constructor
C) Always through the backing field, not the property
D) Through a public setter via reflection

<details><summary>Answer</summary>

**C.** 📖 [Backing fields](https://learn.microsoft.com/en-us/ef/core/modeling/backing-field) — *Field and property access*.
</details>

**B12.** According to *EF Core — Value conversions*, which is a limitation of value converters?
A) They cannot be used with enums
B) One conversion cannot span several columns
C) They cannot be used with strings
D) A separate class must be written

<details><summary>Answer</summary>

**B.** That is why `Money` (2 values) uses a complex type, not a converter. 📖 [Value conversions](https://learn.microsoft.com/en-us/ef/core/modeling/value-conversions) — *Limitations*.
</details>
