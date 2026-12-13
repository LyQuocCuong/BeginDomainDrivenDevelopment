# Lab 00 — Quiz (30 questions)

> Take it **after** finishing the lab (README + Confluence page) and reading the 📚 links. Open this file in **Markdown
> preview** (`Ctrl+Shift+V`) so the answers stay hidden. Write your answers down first, then open the answers.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.
> 📖 points to where to reread; 🔍 🛠️ 💥 🔭 ✅ 🎤 🧯 are sections of the [README](README.md).

## Part A — Lab knowledge

**A1.** Which statement best describes an **Anemic Domain Model**?
A) Entities only hold data with public getters/setters, while business rules live in services/controllers
B) Entities have no properties, only methods
C) Every entity inherits from a shared base class
D) The domain model is generated automatically from the database

<details><summary>Answer</summary>

**A.** "Anemic" = lacking blood: objects shaped like a domain model but with no behaviour; the logic runs off into services.
In ShopFlow.Legacy, `Order` is all `public set`, and its rules are spread over 4 files. 📖 🔍 *Anemic Domain Model vs Rich
Domain Model*.
</details>

**A2.** In `ShopFlow.Legacy`, why does a cancelled order still get shipped?
A) `AdminController.Ship` does not read the order status
B) The database does not store a `Status` column
C) `OrdersController.Cancel` writes `"Canceled"` while `AdminController.Ship` compares with `"Cancelled"`
D) The shipping job runs before the customer cancels

<details><summary>Answer</summary>

**C.** Two spellings of the same concept → the blocking condition is never true. A symptom of having **no shared language**
and a status that is a free `string`. 📖 🔍 the *Symptoms* table; `solution/docs/rule-inventory.md` rule 6.
</details>

**A3.** What does a **characterization test** assert?
A) Behaviour that is correct according to the business specification
B) The system's current behaviour, bugs included
C) The minimum performance of the API
D) The minimum code coverage

<details><summary>Answer</summary>

**B.** A characterization test (Michael Feathers) "photographs" existing behaviour as a safety net for refactoring; to fix a
bug on purpose, you update that test. 📖 🛠️ *Step 2*.
</details>

**A4.** You add a stock check to `OrdersController.Create`. What still happens?
A) There is no longer any way to sell more than the stock
B) Test `SF1001_bug1b` (marketplace) turns red
C) The app no longer builds
D) Marketplace orders still oversell, and two simultaneous requests can still both pass the check

<details><summary>Answer</summary>

**D.** A patch on one entry point does not block the others (`ImportController`), and check-then-act still leaks under
concurrency. The rule needs one single "home". 📖 💥 *Break & Fix*.
</details>

**A5.** Using Marketing's correct rule: 1 AirPods at 5,000,000 VND, a 10% coupon, a 30,000 VND shipping fee. What is the right
total?
A) 4,527,000 VND
B) 4,530,000 VND
C) 4,500,000 VND
D) 5,030,000 VND

<details><summary>Answer</summary>

**B.** The coupon only discounts the goods: 5,000,000 × 0.9 + 30,000 = 4,530,000. The legacy code also discounts the shipping
fee, giving 4,527,000. 📖 🛠️ *Step 2*, rule 4 of the rule inventory.
</details>

**A6.** What is a "Transaction Script" (Fowler, PoEAA)?
A) Organising logic as procedures, each handling one whole use case on the data
B) A SQL script run inside a transaction
C) A kind of SQL Server stored procedure
D) A short name for Unit of Work

<details><summary>Answer</summary>

**A.** `OrderService.CreateOrderAsync` is an example: one procedure does everything for the "place order" use case. It is
not wrong in itself; it breaks down when rules are shared by many use cases and get duplicated. 📖 🔍 the *Transaction
Script* note.
</details>

**A7.** Which statement about DDD is **true**?
A) DDD is a .NET framework
B) Using Repository and Mediator means you are doing DDD
C) DDD requires microservices
D) DDD puts the domain at the centre: developers and domain experts build one model + shared language that lives in the code

<details><summary>Answer</summary>

**D.** DDD is an approach, not a framework or a deployment architecture. Tactical patterns without strategic design are only
"DDD-lite". 📖 🔍 *What DDD is — and is not*.
</details>

**A8.** Which group belongs to **Strategic Design**?
A) Entity, Value Object, Aggregate
B) Repository, Factory, Domain Service
C) Ubiquitous Language, Bounded Context, Context Map, Subdomain
D) Command, Query, Handler

<details><summary>Answer</summary>

**C.** Strategic design answers "how do we split the system, who owns what". Building blocks such as Entity, Aggregate and
Repository belong to tactical design. 📖 🔍 the *Strategic vs Tactical* table.
</details>

**A9.** Which part of ShopFlow is **least worth** a full DDD treatment?
A) The CRUD admin page for the "About the company" section
B) Pricing and promotions
C) The order lifecycle
D) Reserving stock during payment

<details><summary>Answer</summary>

**A.** Simple CRUD with few rules → anemic/CRUD is enough. Prices, promotions and order statuses are where the rules are
complex and where the competitive edge is. 📖 🔍 *When NOT to use DDD*.
</details>

**A10.** How many different formulas for `Order.Total` does the legacy code have?
A) 1
B) 2
C) 4
D) 3 (OrderService, OrdersController.ChangeAddress, ImportController)

<details><summary>Answer</summary>

**D.** Each entry point recomputes the total its own way → `ChangeAddress` loses the coupon. 📖 rule inventory, rule 5.
</details>

**A11.** Why does `LegacyApp` create **a separate SQLite file for each test**?
A) SQLite does not support multiple connections
B) To make tests run faster
C) So every test starts from the same seed data and tests do not affect each other
D) Because `WebApplicationFactory` requires it

<details><summary>Answer</summary>

**C.** Isolated tests → repeatable results (iPhone stock is always 1 at the start). 📖 🛠️ *Step 2*; 🧯 "A second run gives
different numbers".
</details>

**A12.** What is the main benefit of a **Rich Domain Model** over an anemic one for ticket SF-1001?
A) Fewer lines of code
B) The rules live in the object, so every entry point (web, import, admin) has to go through them
C) No database is needed
D) No tests are needed

<details><summary>Answer</summary>

**B.** For example `Order.Ship()` refuses a cancelled order by itself — no entry point can "forget" the rule. 📖 🔍 the
Rich code example.
</details>

**A13.** What does "Big Ball of Mud" refer to?
A) A database that is too large
B) A microservice with too many endpoints
C) A recommended integration pattern
D) A system with no clear structure, where code piles up request after request

<details><summary>Answer</summary>

**D.** A term from Foote & Yoder (1997). It also appears as a "pattern" in Context Mapping (Lab 04) to mark an area with a
poor-quality model. 📖 🔍 *Big Ball of Mud*.
</details>

**A14.** True or false: "A Service Layer is always a sign of an Anemic Domain Model."
A) False — a thin coordinating service layer that calls into a behaviour-rich domain model is perfectly normal
B) True — DDD forbids services
C) True — only controllers may call the domain
D) False — because DDD has no notion of layers

<details><summary>Answer</summary>

**A.** The problem is not having services; it is services **holding the business rules** while entities are empty. A thin
application service is part of Clean Architecture (Lab 14). 📖 🔍; see also the Fowler link in 📚.
</details>

**A15.** According to the rule inventory, which rule **lives nowhere** in the legacy code?
A) The price on an order is the price at the time it was placed
B) Never sell more than is in stock
C) An order must have at least one line
D) Free shipping from 3 items

<details><summary>Answer</summary>

**B.** `OrderService` decrements stock without checking (comment: "the controller already checked"), and the import does
the same. The rule "only paid orders may be shipped" has no home either. 📖 rule inventory, rules 1 and 8.
</details>

**A16.** Why is one `Product` shared by the catalog, the warehouse and shipping a problem?
A) EF Core cannot map large classes
B) SQLite limits the number of columns
C) One model has to serve several contexts with different needs → a change for one context breaks another
D) It is not a problem

<details><summary>Answer</summary>

**C.** This is why we need Bounded Contexts (Lab 03): each context has its own model of a "product". 📖 🔍 the *Symptoms*
table.
</details>

**A17.** You want to fix bug 2 on purpose. What do you do with the test `SF1001_bug2_...`?
A) Delete it, since it asserts the bug
B) Change it to assert the correct behaviour (4,530,000 VND), then fix the code until it is green
C) Mark it `Skip` forever
D) Keep the test as it is and fix the code — a red test is normal

<details><summary>Answer</summary>

**B.** A characterization test is updated when behaviour changes **on purpose**; this is a controlled change. 📖 🎤
question 5.
</details>

**A18.** Which is a **valid reason** not to use DDD for a part of the system?
A) The team is not used to the word "Aggregate" yet
B) The domain is complex and changes often
C) It is the company's core domain
D) That part is simple CRUD, or generic and can be bought/rented

<details><summary>Answer</summary>

**D.** DDD has a cost; it is for the places where business complexity is the main risk (usually the core domain). 📖 🔍
*When NOT to use DDD*; 🎤 question 2.
</details>

## Part B — From the 📚 links

**B1.** According to Martin Fowler's *Domain Driven Design* article, which kind of domain is DDD particularly suited to?
A) Mostly CRUD domains
B) Complex domains, where a lot of often-messy logic needs to be organised
C) Reporting-only domains
D) Real-time, low-latency domains

<details><summary>Answer</summary>

**B.** Fowler writes that the approach is "particularly suited to complex domains" with lots of messy logic to organise.
📖 [Domain Driven Design](https://martinfowler.com/bliki/DomainDrivenDesign.html) — main text.
</details>

**B2.** According to Fowler's *Domain Driven Design*, what does the "Evans Classification" introduced in Evans's book contain?
A) Controller, Service, Repository
B) Model, View, Controller
C) Entities, Value Objects, Service Objects
D) Command, Query, Event

<details><summary>Answer</summary>

**C.** Along with Aggregates. These are the building blocks of tactical design. 📖
[Domain Driven Design](https://martinfowler.com/bliki/DomainDrivenDesign.html); see also [Evans Classification](https://martinfowler.com/bliki/EvansClassification.html).
</details>

**B3.** What does Fowler suggest reading **after** Evans's book, with a focus on strategic design?
A) Vaughn Vernon's 2013 book
B) *Clean Code*
C) *Refactoring*
D) *Design Patterns* (GoF)

<details><summary>Answer</summary>

**A.** Fowler sees Evans's book as essential, and Vernon's 2013 book (*Implementing DDD*) as the next step.
📖 [Domain Driven Design](https://martinfowler.com/bliki/DomainDrivenDesign.html) — *Further Reading*.
</details>

**B4.** In *Anemic Domain Model*, what does Fowler say an anemic model leads to?
A) Only extra RAM usage
B) No harm as long as there are unit tests
C) A slower database
D) Paying all the costs of a domain model without getting any of the benefits

<details><summary>Answer</summary>

**D.** The main cost is O/R mapping; it only pays off when you use strong OO techniques to organise complex logic.
📖 [Anemic Domain Model](https://martinfowler.com/bliki/AnemicDomainModel.html).
</details>

**B5.** According to the Evans quote in *Anemic Domain Model*, what should the Application Layer be like?
A) It holds all business rules
B) Thin, with no business rules or domain knowledge
C) It accesses the database directly, bypassing the domain
D) It holds the state of business objects

<details><summary>Answer</summary>

**B.** The application layer "is kept thin": it coordinates and delegates to domain objects. 📖
[Anemic Domain Model](https://martinfowler.com/bliki/AnemicDomainModel.html) — the Evans quote.
</details>

**B6.** True or false according to Fowler: "Having a Service Layer means having an Anemic Domain Model."
A) True — a service layer is an anti-pattern
B) False — Service Layer advocates use it together with a behaviour-rich domain model
C) True — but only with an ORM
D) False — because a Service Layer is only for microservices

<details><summary>Answer</summary>

**B.** The anti-pattern is when **all behaviour** is pulled into services, not the service layer itself.
📖 [Anemic Domain Model](https://martinfowler.com/bliki/AnemicDomainModel.html).
</details>

**B7.** According to Microsoft's *Designing a DDD-oriented microservice*, when should you apply DDD?
A) To every microservice
B) Only with SQL Server
C) Only to complex microservices with significant business rules; CRUD services can use simpler approaches
D) Only with more than 10 developers

<details><summary>Answer</summary>

**C.** The opening of the article. 📖
[Designing a DDD-oriented microservice](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/ddd-oriented-microservice) — introduction.
</details>

**B8.** In that article, what is the direction of dependencies between the layers of the Ordering service (eShop)?
A) Domain depends on Infrastructure
B) Domain depends on Application
C) No layer depends on any other
D) Application depends on Domain and Infrastructure; Infrastructure depends on Domain; Domain depends on no layer

<details><summary>Answer</summary>

**D.** The domain is the core, made only of POCOs. (Lab 05 tightens this with Clean Architecture: Application does not
depend on Infrastructure.) 📖 same article — *Layers in DDD microservices*.
</details>

**B9.** What does the same article say about the Application layer?
A) It must not contain business rules or domain knowledge, and holds no domain state
B) It is where entities live
C) It must be deployed separately
D) It may call SQL directly

<details><summary>Answer</summary>

**A.** The application layer coordinates; the rules are in the domain layer. Layers are a logical notion, unrelated to how
things are deployed. 📖 same article — *The application layer*.
</details>

**B10.** According to *Design a microservice domain model* (Microsoft), what about a very simple CRUD microservice?
A) Aggregates are still mandatory
B) An anemic domain model may be good enough; the more complex DDD patterns are not worth it
C) Event Sourcing is required
D) No ORM is allowed

<details><summary>Answer</summary>

**B.** The article: "It really depends on what you are implementing"; eShop's Catalog is CRUD so it uses no DDD patterns,
while Ordering does. 📖 [Design a microservice domain model](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-domain-model) — *Rich domain model versus anemic domain model*.
</details>

**B11.** Same article: what is the only entry point for updating an aggregate?
A) The repository
B) A database trigger
C) The aggregate root
D) The controller

<details><summary>Answer</summary>

**C.** The aggregate root "should be the only entry point for updates to the aggregate" — exactly what ShopFlow.Legacy
lacks (Lab 08). 📖 same article — *The Aggregate Root or Root Entity pattern*.
</details>

**B12.** How does Domain Language's *DDD Reference* page describe that document?
A) A complete replacement for Evans's book
B) A video course
C) A .NET-only document
D) A short summary of every definition and pattern in Evans's book (plus 3 new patterns), without full explanations

<details><summary>Answer</summary>

**D.** The page says it complements the book and does not contain the full explanations; the summaries were released under
Creative Commons in 2006. 📖 [DDD Reference](https://www.domainlanguage.com/ddd/reference/).
</details>
