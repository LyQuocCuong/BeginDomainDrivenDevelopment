# Lab 08 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** What is an invariant?
A) A variable that never changes in the code
B) A business condition that is always true before and after every operation on the aggregate
C) A configuration constant
D) An e-mail format check

<details><summary>Answer</summary>

**B.** 📖 🔍 *What is an invariant*.
</details>

**A2.** What is the role of an Aggregate Root?
A) It is the only gateway: the outside only references and changes the aggregate through the root
B) It is the main database table
C) It is the parent class of every entity
D) It is an orchestration service

<details><summary>Answer</summary>

**A.** 📖 🔍 *Aggregate & Aggregate Root*.
</details>

**A3.** How did the SF-1104 bug happen?
A) A database error
B) A user edited the HTML
C) The sync job called `order.Lines.Add(...)` directly on the list, bypassing every rule
D) A flaky network

<details><summary>Answer</summary>

**C.** 📖 🎫.
</details>

**A4.** Why is `public IReadOnlyList<OrderLine> Lines => _lines;` still not safe?
A) `IReadOnlyList` is slow
B) It has no `Count`
C) It cannot be serialised
D) The underlying object is still a `List` — cast it back to `List`/`ICollection` and you can change it

<details><summary>Answer</summary>

**D.** 📖 🔍 *Leaking encapsulation*; 💥 step 3.
</details>

**A5.** What does `_lines.AsReadOnly()` return, and how does it block changes?
A) A `ReadOnlyCollection<T>`: cast to `ICollection` it has `IsReadOnly == true`, and `Add` throws `NotSupportedException`
B) A new copy each time
C) An `ImmutableList<T>`
D) `null`

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 1*; test `Lines_cannot_be_added_from_outside_the_aggregate`.
</details>

**A6.** In ShopFlow, what does the `Order` aggregate contain?
A) Order, Customer, Product
B) Order and its OrderLines
C) Order and Payment
D) Everything with a foreign key to Order

<details><summary>Answer</summary>

**B.** 📖 🔍 the *Aggregate* diagram.
</details>

**A7.** What does "Tell, Don't Ask" mean in this lab?
A) Ask for the state before calling a method
B) Do not use exceptions
C) Call the aggregate's business method and let it check the rules itself, instead of the caller asking for the state and
deciding
D) Never read properties

<details><summary>Answer</summary>

**C.** 📖 🔍 *Tell, Don't Ask*.
</details>

**A8.** Adding a 21st line is rejected. What state is the order in afterwards?
A) It has 21 lines
B) All lines are removed
C) It moves to Cancelled
D) Still 20 lines — a rejected operation leaves nothing behind

<details><summary>Answer</summary>

**D.** Always-valid. 📖 🔍 *Always-valid*; test `An_order_has_at_most_20_lines_and_a_rejected_line_changes_nothing`.
</details>

**A9.** Why is the `MaxLines` guard placed **after** the branch that tops up an existing SKU?
A) So topping up an existing SKU is not wrongly rejected when the order already has 20 lines
B) To run faster
C) The compiler requires it
D) It does not matter

<details><summary>Answer</summary>

**A.** Test `Topping_up_an_existing_sku_does_not_count_as_a_new_line`. 📖 🛠️ *Step 3*; 🧯.
</details>

**A10.** What does `EnsureDraft()` help with?
A) Saving the order to the DB
B) One shared guard for every line operation — the rule "only change while Draft" lives in one place
C) Creating a draft order
D) Sending an e-mail

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 2*; 🔭.
</details>

**A11.** Which order **cannot** be placed?
A) An order with 1 line of 5,000,000 VND
B) An order with 20 lines
C) An order with a total of 0 VND
D) An order with 2 lines of different SKUs

<details><summary>Answer</summary>

**C.** 📖 🔍 the invariants table; 🛠️ *Step 3*.
</details>

**A12.** What happens when you call `Ship()` on an order that is AwaitingPayment?
A) It becomes Shipped
B) It becomes Paid
C) Nothing happens
D) It throws `DomainException` — only a Paid order can be shipped

<details><summary>Answer</summary>

**D.** 📖 🛠️ *Step 4*; test `Only_a_paid_order_can_be_shipped`.
</details>

**A13.** How does `ChangeQuantity` update a line?
A) It replaces the line with a new one, `line with { Quantity = ... }`, since OrderLine is a VO
B) It sets the line's `Quantity` property
C) It deletes the order and recreates it
D) It calls the database

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 2*.
</details>

**A14.** When should OrderLine be a child entity (with an `OrderLineId`) instead of a VO?
A) Never
B) When you need to reference individual lines (exchanging/returning one line) or one SKU may have several lines
C) When the order has more than 20 lines
D) When using PostgreSQL

<details><summary>Answer</summary>

**B.** 📖 🔍 *OrderLine: Value Object or child Entity?*.
</details>

**A15.** What does it mean that the aggregate is the "unit of load/save"?
A) Load the whole aggregate, change it, save the whole aggregate in one transaction
B) Load each line separately
C) One repository per table
D) No transaction needed

<details><summary>Answer</summary>

**A.** 📖 🔍 *Aggregate & Aggregate Root*.
</details>

**A16.** Which criterion should decide an aggregate's boundary?
A) The database foreign keys
B) The number of classes
C) The invariants that must be protected together
D) The UI screens

<details><summary>Answer</summary>

**C.** 📖 🧯 last row (Lab 09 goes deeper).
</details>

**A17.** What does the test `Order_state_can_only_change_through_its_methods` check?
A) Order has no public setters
B) Order has a public constructor
C) Order has exactly 5 states
D) Order can be saved

<details><summary>Answer</summary>

**A.** 📖 the test in `OrderInvariantTests`.
</details>

**A18.** As the number of states and transition rules grows, which direction does the lab suggest?
A) Add more `if`s
B) Store the state as a string
C) Drop the state checks
D) Consider the State pattern or a state machine (Lab 21)

<details><summary>Answer</summary>

**D.** 📖 🛠️ *Step 4*; 🎤 question 5.
</details>

## Part B — From the 📚 links

**B1.** How does Fowler define an aggregate?
A) A table with many columns
B) A cluster of domain objects that can be treated as a single unit
C) A generic collection such as a list or a map
D) A microservice

<details><summary>Answer</summary>

**B.** Example: an order and its line items. 📖 [DDD_Aggregate — Fowler](https://martinfowler.com/bliki/DDD_Aggregate.html).
</details>

**B2.** According to Fowler, what should references from outside the aggregate point to?
A) Only the aggregate root
B) Any object
C) The database
D) The smallest child object

<details><summary>Answer</summary>

**A.** That is how the root can guarantee integrity. 📖 [DDD_Aggregate — Fowler](https://martinfowler.com/bliki/DDD_Aggregate.html).
</details>

**B3.** What does Fowler say about transactions and aggregates?
A) A transaction must span many aggregates
B) Aggregates have nothing to do with transactions
C) Transactions should not cross aggregate boundaries
D) One transaction per child object

<details><summary>Answer</summary>

**C.** The aggregate is also the basic unit of loading and saving. 📖 [DDD_Aggregate — Fowler](https://martinfowler.com/bliki/DDD_Aggregate.html).
</details>

**B4.** According to Fowler, is a list or a map an aggregate in the DDD sense?
A) Yes, every collection is an aggregate
B) Only maps
C) Only lists
D) No — an aggregate is a domain concept (an order, a clinic visit, a playlist), not a generic collection

<details><summary>Answer</summary>

**D.** 📖 [DDD_Aggregate — Fowler](https://martinfowler.com/bliki/DDD_Aggregate.html).
</details>

**B5.** How many parts does Vernon's *Effective Aggregate Design* series have, and what does Part I cover?
A) 3 parts; Part I covers modelling a single aggregate
B) 2 parts; Part I covers event sourcing
C) 5 parts; Part I covers databases
D) Just one part

<details><summary>Answer</summary>

**A.** Part II: how aggregates relate to each other; Part III: the discovery process. 📖 [Effective Aggregate Design — Vernon](https://www.dddcommunity.org/library/vernon_2011/).
</details>

**B6.** According to its introduction page, what does Vernon's series de-emphasise and what does it focus on?
A) De-emphasises performance, focuses on the UI
B) De-emphasises testing, focuses on code
C) De-emphasises navigating the object graph, focuses on the true business consistency constraints
D) De-emphasises the business, focuses on frameworks

<details><summary>Answer</summary>

**C.** 📖 [Effective Aggregate Design — Vernon](https://www.dddcommunity.org/library/vernon_2011/).
</details>

**B7.** According to Khorikov (*Always-Valid Domain Model*), how do input validation and invariants differ?
A) They are fundamentally different
B) They are essentially the same thing; they differ in point of view
C) Invariants only exist in the database
D) Validation only exists in the UI

<details><summary>Answer</summary>

**B.** 📖 [Always-Valid Domain Model](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/) — *Validations vs invariants*.
</details>

**B8.** According to Khorikov, how should an invariant violation be handled, and what about invalid input?
A) Both return a `Result`
B) Both are ignored
C) An invariant violation returns `null`, invalid input throws
D) An invariant violation is exceptional → throw; invalid input → return a `Result`

<details><summary>Answer</summary>

**D.** Lab 13 reuses this idea. 📖 [Always-Valid Domain Model](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/) — *Validations vs invariants*.
</details>

**B9.** Does Khorikov distinguish "data validation" from "business rules validation"?
A) No — all validation stems from business requirements
B) Yes — data validation belongs to the database
C) Yes — business validation belongs to the UI
D) Only in microservices

<details><summary>Answer</summary>

**A.** 📖 [Always-Valid Domain Model](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/) — *Simple vs complex validations*.
</details>

**B10.** For a very large UI form (multi-step input), what does Khorikov suggest instead of loosening the entity's
invariants?
A) Drop validation
B) Give the entity public setters
C) Create a separate entity for the data-entry phase (for example `StudentApplication`)
D) Save straight to the database

<details><summary>Answer</summary>

**C.** 📖 [Always-Valid Domain Model](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/) — *Dealing with huge UI forms*.
</details>

**B11.** According to Azure *Tactical DDD*, how many root entities does an aggregate have?
A) None
B) Exactly one
C) At least two
D) It depends on the number of tables

<details><summary>Answer</summary>

**B.** 📖 [Using tactical DDD to design microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — *Aggregates*.
</details>

**B12.** According to Azure *Tactical DDD*, putting business logic in service classes instead of entities leads to what?
A) An anemic domain model — an antipattern
B) A rich domain model
C) Event sourcing
D) CQRS

<details><summary>Answer</summary>

**A.** 📖 [Using tactical DDD to design microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — *Entities*.
</details>
