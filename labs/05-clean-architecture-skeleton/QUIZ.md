# Lab 05 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** What does Clean Architecture's Dependency Rule say?
A) Source code dependencies may only point inwards; an inner circle knows nothing about the outer ones
B) Each layer may only call the layer directly below it
C) The database is the centre of the system
D) The UI must be written first

<details><summary>Answer</summary>

**A.** 📖 🔍 *Clean Architecture (Robert C. Martin, 2012)*.
</details>

**A2.** In ShopFlow, which project **must not reference** any other project or package?
A) ShopFlow.Api
B) ShopFlow.Infrastructure
C) ShopFlow.Domain
D) ShopFlow.Application

<details><summary>Answer</summary>

**C.** The Domain is a plain C# core. Test `Domain_project_references_no_other_ShopFlow_project`. 📖 🔍 the circles table;
🔭.
</details>

**A3.** Why is `IOrderRepository` placed in the Domain rather than in Infrastructure?
A) Infrastructure may not contain interfaces
B) The side that needs it is the core; putting it in Infrastructure would make the core reference outwards, breaking the
Dependency Rule
C) Interfaces run faster in the Domain
D) EF Core requires it

<details><summary>Answer</summary>

**B.** Dependency Inversion: the core defines the port, the outside implements the adapter. 📖 🔍 *Port & Adapter*; 🎤
question 2.
</details>

**A4.** Where is ShopFlow's "composition root"?
A) `Order.cs`
B) `PlaceOrderHandler`
C) `InMemoryOrderRepository`
D) `Program.cs` of ShopFlow.Api

<details><summary>Answer</summary>

**D.** The one place that wires ports to adapters through DI. 📖 🔍 *Composition root*.
</details>

**A5.** What should the Application layer (`PlaceOrderHandler`) do?
A) Hold every business rule of the order
B) Call `DbContext` directly
C) Return the `Order` entity as JSON
D) Orchestrate the use case: create/load the aggregate, call the business method, save through a port — no rules

<details><summary>Answer</summary>

**D.** The rules live in `Order`; the handler is thin. 📖 🛠️ *Step 3*; 🧯 "The handler contains business ifs".
</details>

**A6.** In Break & Fix, adding EF Core and `[Index]` to `Order` turns which test red?
A) `Domain_does_not_depend_on_frameworks`
B) `Infrastructure_does_not_depend_on_api`
C) No test
D) The Application tests

<details><summary>Answer</summary>

**A.** Fix: configure the index in Infrastructure (Lab 16). 📖 💥.
</details>

**A7.** Why does adding only `using Microsoft.EntityFrameworkCore;` (without using any type) not get caught by the
architecture test?
A) NetArchTest has a bug
B) The compiler always forbids `using`
C) NetArchTest reads the compiled IL, and an unused `using` leaves no trace in IL
D) The Domain has no files

<details><summary>Answer</summary>

**C.** 📖 💥 the closing note.
</details>

**A8.** Does Api referencing Infrastructure violate Clean Architecture?
A) Yes, always
B) No, as long as it is only for DI registration in the composition root and the endpoints do not use Infrastructure types
directly
C) Yes, Api may only reference the Domain
D) No, Api may call the repository implementation directly

<details><summary>Answer</summary>

**B.** 📖 🔍 *Composition root*; 🎤 question 4.
</details>

**A9.** Compared with traditional N-Layer (UI → BLL → DAL), what is the core difference of Clean Architecture?
A) Every dependency points towards the Domain; data access is an adapter plugged into a port
B) It has more projects
C) It uses no database
D) The BLL depends on the DAL

<details><summary>Answer</summary>

**A.** In N-Layer, the BLL depends on the DAL. 📖 🔍 the *Clean Architecture vs N-Layer* table.
</details>

**A10.** Why does `GetOrderHandler` return `OrderDto` instead of `Order`?
A) `Order` cannot be serialised
B) So the domain model is not exposed and its internal structure is not locked in
C) DTOs are faster
D) Minimal APIs do not support classes

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 3*; 🧯 "Returning the Order entity straight as JSON".
</details>

**A11.** What is the clearest benefit of a pure Domain when writing tests?
A) No tests are needed
B) Tests run on every operating system
C) The Application layer can be skipped
D) Business rules can be tested without a web server, database or DI — very fast

<details><summary>Answer</summary>

**D.** 📖 🔭; `OrderTests`.
</details>

**A12.** Lab 16 switches from in-memory to EF Core + PostgreSQL. Which layer has to change?
A) Domain and Application
B) Every layer
C) Infrastructure (and the DI registration)
D) Only the Domain

<details><summary>Answer</summary>

**C.** That is the value of ports & adapters. 📖 🔍 *Port & Adapter*; 🔭.
</details>

**A13.** What does error `NU1008` mean when adding a new project?
A) The .NET SDK is missing
B) Wrong namespace name
C) The csproj declares a `Version` while the repo manages versions centrally (`Directory.Packages.props`)
D) The `global.json` file is missing

<details><summary>Answer</summary>

**C.** 📖 🧯.
</details>

**A14.** Which statement is **true**?
A) Having 4 Clean Architecture projects means you are doing DDD
B) DDD requires exactly 4 layers
C) Clean Architecture replaces the Ubiquitous Language
D) Clean Architecture is the frame; DDD is how you design the model inside the Domain

<details><summary>Answer</summary>

**D.** 📖 🧯 last row.
</details>

**A15.** Which layer does `DbContext` belong to?
A) Infrastructure
B) Domain
C) Application
D) Api

<details><summary>Answer</summary>

**A.** 📖 🔍 the circles table; 🧯.
</details>

**A16.** Why does `ArchitectureTests` use `Assembly.Load("ShopFlow.Domain")` instead of `typeof(...)`?
A) It is faster
B) So the test file compiles even when the layers do not exist yet (Lab 05's start)
C) NetArchTest requires it
D) `typeof` cannot be used in xUnit

<details><summary>Answer</summary>

**B.** In start the tests are red because the assembly cannot be loaded; once it is referenced, they turn green. 📖
`LayerDependencyTests.cs`; 🧯 first row.
</details>

**A17.** Which problem of the `start/` prototype is **not** solved by separating layers?
A) Rules cannot be tested without a database
B) Rules are copied between endpoints
C) The model is shaped by the database
D) Overselling stock when two requests arrive at the same time

<details><summary>Answer</summary>

**D.** Concurrency needs its own solution (Lab 18). The other three are all caused by mixing layers. 📖 🔍 *Everything in
one place*.
</details>

**A18.** What is Hexagonal Architecture also called?
A) Ports and Adapters
B) N-Tier
C) MVC
D) Microservices

<details><summary>Answer</summary>

**A.** By Alistair Cockburn; Clean Architecture brings these ideas together. 📖 🔍 *Clean Architecture*.
</details>

## Part B — From the 📚 links

**B1.** According to Uncle Bob, which architectures are the forerunners of Clean Architecture?
A) MVC, MVVM, MVP
B) Hexagonal, Onion, Screaming Architecture, DCI, BCE
C) SOA, ESB, Microservices
D) Layered, Pipe-and-filter, Blackboard

<details><summary>Answer</summary>

**B.** 📖 [The Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) — opening.
</details>

**B2.** According to Uncle Bob, what does the **Entities** circle contain?
A) Controllers and Presenters
B) The database and web framework
C) Application-specific business rules
D) Enterprise-wide business rules, the least likely to change when something external changes

<details><summary>Answer</summary>

**D.** Application-specific rules live in the Use Cases circle. 📖 [The Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) — *Entities*.
</details>

**B3.** What does Uncle Bob say about the Web and the Database?
A) They are "details"
B) They are the centre of the architecture
C) They must be chosen before designing
D) They belong in the Entities circle

<details><summary>Answer</summary>

**A.** 📖 [The Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) — *Frameworks and Drivers*.
</details>

**B4.** According to Uncle Bob, how do you handle flow of control that must go from an inner circle to an outer one?
A) Let the inner circle reference the outer one directly
B) Use global variables
C) Use Dependency Inversion: the inner circle defines an interface (output port), the outer circle implements it
D) Merge the two circles

<details><summary>Answer</summary>

**C.** 📖 [The Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) — *Crossing boundaries*.
</details>

**B5.** According to Uncle Bob, what should the data crossing the boundaries between circles be?
A) Entities
B) Database rows (row structures)
C) Simple, isolated data structures
D) HTTP request objects

<details><summary>Answer</summary>

**C.** Do not pass Entities or database rows across a boundary. 📖 [The Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) — *What data crosses the boundaries*.
</details>

**B6.** According to Microsoft (*Common web application architectures*), how does a "layer" differ from a "tier"?
A) A layer is a logical separation; a tier is a physical deployment separation
B) They are synonyms
C) A layer is physical; a tier is logical
D) A tier is only for databases

<details><summary>Answer</summary>

**A.** An N-layer application can still run on one tier. 📖 [Common web application architectures](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) — *What are layers?*.
</details>

**B7.** According to Microsoft, what belongs to the **Application Core** in Clean Architecture?
A) DbContext and Migrations
B) Controllers and Middleware
C) FileLogger and SmtpNotifier
D) Entities, Aggregates, Interfaces, Domain Services, Specifications, Domain Events

<details><summary>Answer</summary>

**D.** EF Core, loggers and SMTP belong to Infrastructure; controllers/middleware to the UI. 📖 [Common web application architectures](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) — *Application Core types*.
</details>

**B8.** What does Microsoft say about the UI layer referencing Infrastructure?
A) It is strictly forbidden
B) It may reference it to wire up DI, but actual references should be limited to the composition root
C) Every controller must use the repository implementation directly
D) The UI must contain the DbContext

<details><summary>Answer</summary>

**B.** 📖 [Common web application architectures](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) — *UI Layer*.
</details>

**B9.** According to the NetArchTest README, what inspired the library?
A) Java's ArchUnit
B) JUnit
C) SonarQube
D) Roslyn Analyzers

<details><summary>Answer</summary>

**A.** NetArchTest is a fluent API for checking architecture rules in unit tests. 📖 [NetArchTest](https://github.com/BenMorris/NetArchTest) — introduction.
</details>

**B10.** In NetArchTest, which part of the API do `Should()` / `ShouldNot()` belong to?
A) Predicates
B) Executors
C) Policies
D) Conditions

<details><summary>Answer</summary>

**D.** Predicates are `That/And/Or`; executors are `GetTypes/GetResult`. 📖 [NetArchTest](https://github.com/BenMorris/NetArchTest) — *Writing rules*.
</details>

**B11.** What does NetArchTest let you group several rules into?
A) A Pipeline
B) A Policy (`Policy.Define(...).For(...).Add(...).Evaluate()`)
C) A Specification
D) A Saga

<details><summary>Answer</summary>

**B.** 📖 [NetArchTest](https://github.com/BenMorris/NetArchTest) — *Grouping rules into Policies*.
</details>

**B12.** What is the `min-clean` template of ardalis/CleanArchitecture for?
A) Large, long-lived systems with many projects
B) Microservices only
C) MVPs and small apps: one project organised by vertical slice, with boundaries guarded by NsDepCop
D) Desktop applications

<details><summary>Answer</summary>

**C.** The full `clean-arch` version has Core, UseCases, Infrastructure, Web. 📖 [ardalis/CleanArchitecture](https://github.com/ardalis/CleanArchitecture) — *Getting Started*.
</details>
