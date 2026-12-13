# Lab 14 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Which use case is a **command**?
A) `GetOrderByIdQuery`
B) `CancelOrderCommand`
C) A customer's list of orders
D) A price lookup

<details><summary>Answer</summary>

**B.** It changes state and can be refused. 📖 🔍 *Command vs Query*.
</details>

**A2.** What must a query in ShopFlow **not** do?
A) Read a repository
B) Map to a DTO
C) Change state or raise domain events
D) Return null when nothing is found

<details><summary>Answer</summary>

**C.** 📖 🔍 the *Command vs Query* table; 🧯.
</details>

**A3.** What should a command return?
A) As little as possible: a `Result` or an id
B) The whole aggregate
C) The full list of orders
D) An `IQueryable`

<details><summary>Answer</summary>

**A.** 📖 🎤 question 4.
</details>

**A4.** Why not return the `Order` entity from a use case?
A) It is slow
B) `Order` cannot be serialised
C) C# forbids it
D) The API contract becomes tied to the domain model (exposing `DomainEvents`…), and the presentation layer could call
domain methods, bypassing the use case

<details><summary>Answer</summary>

**D.** 📖 🔍 *Why not return the entity*.
</details>

**A5.** How does `SendAsync(new PlaceOrderCommand(...))` know the return type is `Result<Guid>`?
A) A manual cast
B) `PlaceOrderCommand : ICommand<Result<Guid>>` — the compiler infers `TResult`
C) It reads a configuration file
D) Reflection at runtime

<details><summary>Answer</summary>

**B.** 📖 🔍 *Dispatcher*; 🛠️ *Step 1*.
</details>

**A6.** How does the dispatcher use reflection?
A) It calls `MethodInfo.Invoke` on every request
B) It does not
C) Once per request type, to build a generic invoker, cached in a `ConcurrentDictionary`
D) At compile time

<details><summary>Answer</summary>

**C.** 📖 🔍; 🔭.
</details>

**A7.** What happens when you send a command that has no handler?
A) `InvalidOperationException` — a wiring bug, not a business error
B) It returns `Result.Failure`
C) It is ignored
D) 404

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 2*; 🔭.
</details>

**A8.** What is the benefit of `AddHandlersFrom(assembly)`?
A) It runs faster
B) Adding a use case does not require editing `DependencyInjection.cs`; you cannot forget to register it
C) ASP.NET requires it
D) It reduces the number of tests

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 3*.
</details>

**A9.** With which lifetime are handlers registered?
A) Singleton
B) Transient
C) Scoped
D) They are not registered

<details><summary>Answer</summary>

**C.** Handlers use repositories (scoped). 📖 the `AddHandlersFrom` code.
</details>

**A10.** What is the common shape of a command handler?
A) Validate → return a DTO
B) Call a query → return an entity
C) Save → load → call the domain
D) Load the aggregate → call the domain method → save → dispatch events

<details><summary>Answer</summary>

**D.** 📖 🛠️ *Step 4*.
</details>

**A11.** Which convention test catches the Break & Fix?
A) `Use_cases_never_return_domain_objects`
B) `Every_use_case_has_exactly_one_handler`
C) `Domain_does_not_depend_on_frameworks`
D) `Every_error_code_is_unique`

<details><summary>Answer</summary>

**A.** 📖 💥.
</details>

**A12.** In Break & Fix, why does the build stay green?
A) The compiler does not know the "never return domain objects" convention — only the convention test does
B) There is a `#pragma`
C) The handler is not registered
D) The build is red

<details><summary>Answer</summary>

**A.** 📖 💥 step 2.
</details>

**A13.** What does an endpoint in `Program.cs` do after Lab 14?
A) Calls the repository
B) Holds the pricing rules
C) HTTP → command/query → `IDispatcher` → HTTP
D) Creates an `Order` with `new`

<details><summary>Answer</summary>

**C.** 📖 🛠️ *Step 5*.
</details>

**A14.** What does "simple" CQRS mean in Lab 14?
A) Two databases
B) Event sourcing
C) A message broker
D) The same database, with the reading and writing code separated

<details><summary>Answer</summary>

**D.** Lab 17 splits off a real read side. 📖 🔍.
</details>

**A15.** What kind of type are commands and queries in ShopFlow (according to the convention test)?
A) Classes with setters
B) Immutable `sealed record`s
C) Structs
D) Interfaces

<details><summary>Answer</summary>

**B.** 📖 🔭.
</details>

**A16.** Why does ShopFlow write its own dispatcher instead of using the latest MediatR?
A) MediatR does not support .NET 10
B) MediatR is slow
C) MediatR ≥ 13 has a commercial licence that needs a licence key
D) MediatR has no generics

<details><summary>Answer</summary>

**C.** 📖 🔍 *Dispatcher: why write our own?*; CLAUDE.md.
</details>

**A17.** Why is a handler calling another handler through the dispatcher a problem?
A) It uses the dispatcher as a service locator and the flow becomes hard to follow; shared logic belongs in a domain service
B) It does not compile
C) It is 10 times slower
D) It is not a problem

<details><summary>Answer</summary>

**A.** 📖 🧯.
</details>

**A18.** What does Lab 14 change in `DomainEventDispatcher` compared with Lab 12?
A) It no longer dispatches events
B) It dispatches before saving
C) It drops DI
D) It builds an `EventInvoker<TEvent>` once per event type instead of `MethodInfo.Invoke` every time

<details><summary>Answer</summary>

**D.** 📖 🔍 *Dispatcher*.
</details>

## Part B — From the 📚 links

**B1.** According to Fowler, what is the core thing CQRS allows?
A) Using one model to update that is different from the model used to read
B) Dropping the database
C) No need for tests
D) Merging reads and writes

<details><summary>Answer</summary>

**A.** 📖 [CQRS — Fowler](https://martinfowler.com/bliki/CQRS.html).
</details>

**B2.** What is Fowler's view of CQRS for most systems?
A) Always use it
B) CQRS adds risky complexity to most systems; be very cautious
C) It is mandatory with DDD
D) Only with NoSQL

<details><summary>Answer</summary>

**B.** 📖 [CQRS — Fowler](https://martinfowler.com/bliki/CQRS.html) — *When to use it*.
</details>

**B3.** According to Fowler, at what scope should CQRS be applied?
A) The whole system
B) Only the UI
C) Only specific parts (a bounded context), not the whole system
D) Only the database

<details><summary>Answer</summary>

**C.** 📖 [CQRS — Fowler](https://martinfowler.com/bliki/CQRS.html) — *When to use it*.
</details>

**B4.** According to the Azure CQRS pattern, how should commands be named?
A) "Set ReservationStatus to Reserved"
B) After the table
C) CRUD-style (`UpdateRow`)
D) As business tasks, for example "Book hotel room"

<details><summary>Answer</summary>

**D.** 📖 [CQRS pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs) — *Solution*.
</details>

**B5.** According to the Azure CQRS pattern, which are the problems/considerations when using CQRS?
A) Added complexity, messaging challenges, eventual consistency
B) It does not scale
C) It is not secure
D) Schemas cannot be separated

<details><summary>Answer</summary>

**A.** 📖 [CQRS pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs) — *Problems and considerations*.
</details>

**B6.** According to the Azure CQRS pattern, when **might CQRS not be suitable**?
A) When reads outnumber writes
B) When the domain/business rules are simple and CRUD is enough
C) With a task-based UI
D) When many people collaborate

<details><summary>Answer</summary>

**B.** 📖 [CQRS pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs) — *When to use this pattern*.
</details>

**B7.** How does Microsoft (*simplified CQRS*) define CQS?
A) One database per class
B) Each method both returns state and changes state
C) Each method either returns state or changes state, never both
D) One queue per service

<details><summary>Answer</summary>

**C.** Defined by Bertrand Meyer. 📖 [Apply simplified CQRS and DDD patterns](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/apply-simplified-microservice-cqrs-ddd-patterns).
</details>

**B8.** How does eShop's ordering microservice apply simplified CQRS?
A) One database, two logical models; DDD patterns only on the command/transactional side
B) Two databases synchronised by events
C) Event sourcing
D) Nothing is separated

<details><summary>Answer</summary>

**A.** Queries are not constrained by aggregates. 📖 [Apply simplified CQRS and DDD patterns](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/apply-simplified-microservice-cqrs-ddd-patterns).
</details>

**B9.** According to Microsoft (*application layer*), what are the characteristics of a command?
A) It is an event that already happened
B) It is published to many receivers
C) It may be processed any number of times
D) Imperative, processed once, a request that can be refused; sent to **one** receiver

<details><summary>Answer</summary>

**D.** 📖 [Implement the application layer using the Web API](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-application-layer-implementation-web-api) — *The command class*.
</details>

**B10.** According to the same article, how many command handlers should each command have, and where does the domain logic
go?
A) One handler for many commands; logic in the handler
B) One handler per command; all domain logic in the domain classes
C) No handler needed
D) Many handlers; logic in the controller

<details><summary>Answer</summary>

**B.** 📖 [Implement the application layer using the Web API](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-application-layer-implementation-web-api) — *The Command handler class*.
</details>

**B11.** What reasons does the *application layer* article give for using the Mediator pattern?
A) Speeding up the database
B) ASP.NET Core requires it
C) Less coupling, isolated concerns, and a place to attach decorators/pipelines (logging, validation)
D) It replaces DI

<details><summary>Answer</summary>

**C.** 📖 [Implement the application layer using the Web API](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-application-layer-implementation-web-api) — *Use the Mediator pattern*.
</details>

**B12.** According to Jimmy Bogard, who is the free Community edition of MediatR v13 for?
A) Every company
B) Individuals only
C) There is no free edition
D) Companies/individuals with under USD 5 million revenue a year, education, non-production environments

<details><summary>Answer</summary>

**D.** It still needs a licence key (for auditing). 📖 [AutoMapper and MediatR commercial editions launch today](https://www.jimmybogard.com/automapper-and-mediatr-commercial-editions-launch-today/).
</details>
