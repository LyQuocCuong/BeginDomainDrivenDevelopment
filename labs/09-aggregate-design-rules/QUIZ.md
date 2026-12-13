# Lab 09 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** What is the root mistake behind the "Customer god aggregate"?
A) Wrong data types
B) Drawing the aggregate boundary along data relationships instead of the invariants that must be consistent immediately
C) A missing index
D) Using a Guid as the key

<details><summary>Answer</summary>

**B.** 📖 🔍 *Mistaking "related" for "same aggregate"*.
</details>

**A2.** Which rule is **not** one of Vernon's 4 rules?
A) Protect true invariants inside a consistency boundary
B) Design small aggregates
C) Reference other aggregates by ID
D) Each database table is an aggregate

<details><summary>Answer</summary>

**D.** The fourth rule is to use eventual consistency outside the boundary. 📖 🔍 the *4 rules* table.
</details>

**A3.** Why does the "god" Customer cause `DbUpdateConcurrencyException` at peak hours?
A) Two unrelated operations (adding to the cart, paying for another order) change the same aggregate → the same version
B) The database is overloaded
C) The network is slow
D) A missing primary key

<details><summary>Answer</summary>

**A.** 📖 🎫; 🔍 *Measured costs*.
</details>

**A4.** How many objects are in the "god" Customer's graph after 30 paid orders, roughly?
A) 4
B) 12
C) 343
D) 30

<details><summary>Answer</summary>

**C.** And it keeps growing with history. 📖 🔍 the *Measured costs* table.
</details>

**A5.** After the split, how does an Order know its customer?
A) A `Customer` property
B) `CustomerId`
C) The customer's name
D) It does not know

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 4*; test `Order_refers_to_its_customer_by_CustomerId`.
</details>

**A6.** What does `Order.CustomerEmail` mean after Lab 09?
A) A live link to the Customer's current e-mail
B) A foreign key
C) A copy of the e-mail at checkout — if the customer changes it later, the old invoice does not change
D) It is no longer used

<details><summary>Answer</summary>

**C.** 📖 🛠️ *Step 4*.
</details>

**A7.** Why does a `CartItem` have no price?
A) The price is decided at checkout (Pricing), not frozen in the cart
B) The price is a secret
C) Money cannot be serialised
D) It was forgotten

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 3*; 🧯.
</details>

**A8.** How is the rule "a customer has at most 3 unpaid orders" handled in the new design?
A) Kept in Customer
B) Dropped entirely
C) Moved into Order
D) Checked when placing the order by a domain service (Lab 10) + a corrective policy (a job cancelling overdue orders)

<details><summary>Answer</summary>

**D.** 📖 🛠️ *Step 2*; canvas *Corrective Policies*; 🎤 question 3.
</details>

**A9.** "1 transaction changes only 1 aggregate" — what if several aggregates must be updated?
A) Merge them all into one aggregate
B) Several transactions linked by domain events / a process (eventual consistency)
C) Turn off transactions
D) Use a stored procedure

<details><summary>Answer</summary>

**B.** 📖 🔍 *4 rules*.
</details>

**A10.** What does the test `Aggregates_reference_each_other_only_by_identity` detect?
A) A field of an aggregate root whose type (or collection type) is another aggregate root
B) An aggregate without an Id
C) An Id that is not a v7 Guid
D) An aggregate with a public setter

<details><summary>Answer</summary>

**A.** 📖 🛠️ end; 💥.
</details>

**A11.** In Break & Fix, you need the customer's name to print the invoice. What should you do instead of adding
`Order.Customer`?
A) Add `Order.Customer` but private
B) A separate query on the read side, or snapshot the needed data at checkout
C) Save Customer and Order in one `SaveChanges`
D) Remove the customer's name from the invoice

<details><summary>Answer</summary>

**B.** 📖 💥 step 4.
</details>

**A12.** Why should Cart be its own aggregate?
A) Cart has many methods
B) Cart uses a Guid
C) It changes constantly while the customer browses — it should not share a boundary/version with the customer profile or
the orders
D) Cart has no invariants

<details><summary>Answer</summary>

**C.** 📖 the comment in `Cart.cs`; canvas *Throughput*.
</details>

**A13.** Which two boxes of the Aggregate Design Canvas usually reveal an aggregate that is too big?
A) Throughput and Size
B) Name and Description
C) Handled Commands and Created Events
D) State Transitions and Name

<details><summary>Answer</summary>

**A.** 📖 🔍 *Aggregate Design Canvas*.
</details>

**A14.** What is the risk of applying "small aggregates" mechanically?
A) It runs slower
B) Splitting a true invariant in two → it can no longer be protected in one transaction
C) No risk
D) It cannot be tested

<details><summary>Answer</summary>

**B.** Rule 1 (protect true invariants) comes first. 📖 🧯 last row.
</details>

**A15.** Which question helps convince the business to accept eventual consistency?
A) "Do we need a database?"
B) "How many users are there?"
C) "Which cloud do we use?"
D) "What if these two things are a few seconds out of step?"

<details><summary>Answer</summary>

**D.** 📖 🎤 question 4.
</details>

**A16.** Why does ShopFlow reference by ID (Vernon) rather than by object reference?
A) Clear boundaries, no accidental change to another aggregate, small loads, ready for splitting services, combined with
strongly-typed IDs
B) IDs are faster in every case
C) EF Core does not support navigations
D) Because Khorikov recommends it

<details><summary>Answer</summary>

**A.** 📖 🔍 the *Reference by ID or by object?* table.
</details>

**A17.** Concurrency per aggregate: what does each aggregate have to detect conflicts (Lab 18)?
A) A global lock
B) A log table
C) A version
D) Its own thread

<details><summary>Answer</summary>

**C.** 📖 🔍 *Measured costs*.
</details>

**A18.** In the solution, which file in `Domain/Ordering` uses the `ShopFlow.Domain.Carts` namespace?
A) `Order.cs`
B) `OrderLine.cs`
C) `IOrderRepository.cs`
D) None — Order and Cart do not know each other

<details><summary>Answer</summary>

**D.** 📖 🔭.
</details>

## Part B — From the 📚 links

**B1.** How does the Aggregate Design Canvas define an aggregate?
A) A database table
B) A graph of objects that is a consistency boundary for the domain's policies
C) A microservice
D) A DTO

<details><summary>Answer</summary>

**B.** 📖 [Aggregate Design Canvas](https://github.com/ddd-crew/aggregate-design-canvas) — introduction.
</details>

**B2.** Which box is **not** on the Aggregate Design Canvas?
A) Corrective Policies
B) Throughput
C) Database Schema
D) Enforced Invariants

<details><summary>Answer</summary>

**C.** The boxes: Name, Description, State Transitions, Enforced Invariants, Corrective Policies, Handled Commands, Created
Events, Throughput, Size. 📖 [Aggregate Design Canvas](https://github.com/ddd-crew/aggregate-design-canvas).
</details>

**B3.** According to the canvas, what can **many** corrective policies be a sign of?
A) A lot of business logic has been pushed out of the aggregate
B) A perfect aggregate
C) The need for another database
D) The need for more UI

<details><summary>Answer</summary>

**A.** 📖 [Aggregate Design Canvas](https://github.com/ddd-crew/aggregate-design-canvas) — *Enforced Invariants & Corrective Policies*.
</details>

**B4.** According to the canvas, what does the *Size* box measure?
A) The number of table columns
B) The class's size in bytes
C) The number of methods
D) The number of events per aggregate instance (snapshots can help when it grows)

<details><summary>Answer</summary>

**D.** 📖 [Aggregate Design Canvas](https://github.com/ddd-crew/aggregate-design-canvas) — *9. Size*.
</details>

**B5.** According to the canvas, what can too many state transitions mean?
A) The process boundaries are modelled wrongly
B) A good aggregate
C) More enums are needed
D) Event sourcing is needed

<details><summary>Answer</summary>

**A.** Conversely, overly simple transitions may mean an anaemic aggregate. 📖 [Aggregate Design Canvas](https://github.com/ddd-crew/aggregate-design-canvas) — *3. State Transitions*.
</details>

**B6.** What does Khorikov (*reference or Id?*) recommend by default?
A) Always use the Id
B) Prefer a direct reference to the aggregate, based on the Persistence Ignorance test
C) Use the name as the key
D) Use a string

<details><summary>Answer</summary>

**B.** 📖 [Link to an aggregate: reference or Id?](https://enterprisecraftsmanship.com/posts/link-to-an-aggregate-reference-or-id/).
</details>

**B7.** What does Khorikov call the Id in that article?
A) A perfect Value Object
B) A business concept
C) A leaking abstraction
D) An Entity

<details><summary>Answer</summary>

**C.** He advises comparing entities with `Equals`/`==` instead of comparing `Id`s. 📖 [Link to an aggregate: reference or Id?](https://enterprisecraftsmanship.com/posts/link-to-an-aggregate-reference-or-id/).
</details>

**B8.** According to Khorikov's Update section, where is the Id the only option?
A) In value objects
B) In the UI
C) In unit tests
D) In repositories and application services

<details><summary>Answer</summary>

**D.** 📖 [Link to an aggregate: reference or Id?](https://enterprisecraftsmanship.com/posts/link-to-an-aggregate-reference-or-id/) — Update.
</details>

**B9.** Which approach of Vernon's does Khorikov cite as a good choice when using Ids?
A) Strongly-typed Ids such as `CustomerId`
B) Use `int`
C) Use a string
D) Use the customer's name

<details><summary>Answer</summary>

**A.** 📖 [Link to an aggregate: reference or Id?](https://enterprisecraftsmanship.com/posts/link-to-an-aggregate-reference-or-id/) — *A relationship between aggregates*.
</details>

**B10.** According to its introduction page, how are the rules in *Effective Aggregate Design* described?
A) Mandatory rules of the C# language
B) "Rules of thumb" reflecting the consensus view of DDD experts
C) ISO standards
D) Microsoft regulations

<details><summary>Answer</summary>

**B.** 📖 [Effective Aggregate Design — Vernon](https://www.dddcommunity.org/library/vernon_2011/).
</details>

**B11.** According to Azure *Tactical DDD*, how should aggregates reference each other?
A) Only by identity
B) By object reference
C) By foreign keys with cascade delete
D) By name

<details><summary>Answer</summary>

**A.** 📖 [Using tactical DDD to design microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — *Aggregates*.
</details>

**B12.** According to Azure *Tactical DDD*, how is consistency between aggregates achieved?
A) Distributed transactions
B) Merging aggregates
C) Eventual consistency through domain events
D) Table locks

<details><summary>Answer</summary>

**C.** 📖 [Using tactical DDD to design microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — *Aggregates*.
</details>
