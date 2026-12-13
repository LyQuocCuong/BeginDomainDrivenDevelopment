# Lab 26 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Why is putting `if (!user.IsAdmin && order.CustomerId != user.Id)` in the endpoint wrong?
A) It is slow
B) It only guards that one door. The mobile app, the chatbot or a job sending the command directly gets through, and
every door copies the rule and they drift apart
C) ASP.NET Core forbids it
D) It is not wrong

<details><summary>Answer</summary>

**B.** 📖 🔍, 💥 scenario 1.
</details>

**A2.** How does "double dispatch" work in the lab?
A) The handler calls the policy twice
B) The caller calls `order.Cancel(policy)`, then the order calls back `policy.Allows(this)`. The result depends on both
the order and the kind of policy
C) The order calls itself twice
D) The dispatcher sends the command twice

<details><summary>Answer</summary>

**B.** 📖 🔍 the diagram.
</details>

**A3.** Why does the lab **remove** the parameterless `Cancel()`?
A) To be tidy
B) So every entry point is forced to say "who is cancelling". No one can forget the rule
C) EF requires it
D) It is no longer used

<details><summary>Answer</summary>

**B.** 📖 🔍 "Double dispatch".
</details>

**A4.** In `Order.Cancel(policy)`, what is checked **first**?
A) The policy
B) The order's own lifecycle (already cancelled? already paid?). Only if the lifecycle allows it is the policy asked
C) The reason
D) A random order

<details><summary>Answer</summary>

**B.** 📖 `The_order_checks_its_lifecycle_first_and_only_then_asks_the_policy`.
</details>

**A5.** Customer A tries to cancel customer B's order. What is the result?
A) 403 Forbidden
B) `order.not_found` (404): exactly the same answer as an order that does not exist, so it does not reveal that the order
ID is real
C) 200
D) `order.already_paid`

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 1, `Another_customers_order_is_a_404_not_a_403`.
</details>

**A6.** A support agent cancels an order but the reason is only spaces. What is the result?
A) Success
B) `order.reason_required`
C) `order.not_found`
D) An exception

<details><summary>Answer</summary>

**B.** 📖 the "agent without a reason" row.
</details>

**A7.** An order is placed at 09:00. The job runs at 09:00 the next day (exactly 24 hours). What is the result?
A) Refused, it must be more than 24 hours
B) Cancelled: the condition is `now - placed >= 24h`
C) An error
D) It depends on the time zone

<details><summary>Answer</summary>

**B.** 📖 the "system, exactly 24 hours" row.
</details>

**A8.** Why does `OverduePaymentCancellation` take `now` through its constructor instead of reading
`DateTimeOffset.UtcNow`?
A) Speed
B) The Domain stays pure: it reads no clock, and tests can pass in any moment
C) `UtcNow` is wrong
D) Because of EF

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 1.
</details>

**A9.** Why is the `PlacedAt` column **nullable**?
A) NOT NULL was forgotten
B) Orders placed before Lab 26 have no placement time, and a migration must not invent one. The policy treats `null` as
"never auto-cancel"
C) Postgres does not support it
D) Because of Draft

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 2, the "system, no placement time" row.
</details>

**A10.** Why is `PlacedAt` stored in **UTC**?
A) For looks
B) Npgsql only writes a `DateTimeOffset` with offset 0 to `timestamptz`. Storing +07:00 makes every checkout fail
C) Vietnam uses UTC
D) It does not matter

<details><summary>Answer</summary>

**B.** 📖 💥 scenario 2.
</details>

**A11.** In the `CancelOverdueOrdersHandler` job, what are the roles of the SQL query and of the policy?
A) The query decides, the policy is skipped
B) The query only **finds candidates** quickly. The policy **decides** for each order and has the last word
C) Both decide
D) There is no query

<details><summary>Answer</summary>

**B.** 📖 `The_policy_has_the_last_word_even_when_the_query_returns_too_much`.
</details>

**A12.** Why does the job save **each order** separately instead of the whole batch at once?
A) To be slower
B) One transaction per aggregate (Lab 09): a failure on one order does not spoil the others
C) EF cannot save many
D) Because of Postgres

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 3.
</details>

**A13.** A `CancelOrderCommand` carries both `CustomerId` and `AgentId`. What is the result?
A) The customer wins
B) `validation.failed`: it must name exactly **one** canceller
C) The agent wins
D) It is cancelled twice

<details><summary>Answer</summary>

**B.** 📖 `A_cancellation_says_who_asks_exactly_once`.
</details>

**A14.** Break & Fix 1 moves the ownership check up to the endpoint. Why do the API tests stay green?
A) The API tests are wrong
B) The endpoint still guards **its own door**. The hole only shows when the command is sent through another door (the
Application test)
C) The API does not call the domain
D) Because of a cache

<details><summary>Answer</summary>

**B.** 📖 💥 scenario 1.
</details>

**A15.** What does `OrderCancelled` carry in addition in Lab 26, and why?
A) Nothing changes
B) `CancelledBy` and `Reason`: the customer e-mail, reports and support read from one source
C) The amount
D) The list of order lines

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 2.
</details>

**A16.** In the comparison table's `switch` and Visitor designs, what does Order need in order to be cancelled?
A) Nothing
B) An "allow everything" policy (`Unchecked`). The rule lives outside the aggregate, so the aggregate must trust the
caller
C) A repository
D) A visitor

<details><summary>Answer</summary>

**B.** 📖 🔭.
</details>

**A17.** A shipper reports a "customer refused delivery" as a new kind of canceller. Which design can add it **without
editing** Order or existing code?
A) `switch`
B) Policy: add one `ICancellationPolicy` class
C) Visitor: add a `Visit` to the interface and to every visitor
D) The endpoint

<details><summary>Answer</summary>

**B.** 📖 ⚖️.
</details>

**A18.** By the lab's convention, how does a Policy differ from a Strategy?
A) A Policy is a library
B) The structure is the same (Evans: Strategy a.k.a. Policy). The lab says "Policy" when the rule decides **whether
something is allowed** (it may refuse), and "Strategy" when it only **calculates**
C) Strategies live in Infrastructure
D) A Policy has no interface

<details><summary>Answer</summary>

**B.** 📖 ⚖️.
</details>

## Part B — From the 📚 links

**B1.** According to *Refactoring.Guru — Visitor and Double Dispatch*, when is a method **overload** chosen?
A) At runtime, by the object's real type
B) At **compile** time, by the static type of the argument (early binding)
C) At random
D) On the first call

<details><summary>Answer</summary>

**B.** 📖 [Visitor and Double Dispatch](https://refactoring.guru/design-patterns/visitor-double-dispatch).
</details>

**B2.** In that example, `export(Shape)` is called with a `Circle` through a parameter of type `Shape`. What is printed?
A) "Exporting circle"
B) "Exporting shape": the overload is chosen by the static type
C) A compile error
D) Nothing

<details><summary>Answer</summary>

**B.** 📖 [Visitor and Double Dispatch](https://refactoring.guru/design-patterns/visitor-double-dispatch).
</details>

**B3.** How does Visitor use double dispatch?
A) The visitor checks `instanceof`
B) Each element overrides `accept(v)` and calls `v.visit(this)`. The runtime picks `accept`, and the compiler picks the
right `visit` overload from the type of `this`
C) Reflection
D) Generics

<details><summary>Answer</summary>

**B.** 📖 [Visitor and Double Dispatch](https://refactoring.guru/design-patterns/visitor-double-dispatch).
</details>

**B4.** According to that page, is double dispatch the **main** purpose of Visitor?
A) Yes
B) No. The main purpose is to add operations to a class hierarchy without changing those classes
C) It is about speed
D) It replaces inheritance

<details><summary>Answer</summary>

**B.** 📖 [Visitor and Double Dispatch](https://refactoring.guru/design-patterns/visitor-double-dispatch).
</details>

**B5.** According to *Refactoring.Guru — Visitor*, which drawback is listed?
A) It violates Open/Closed
B) You must update **every visitor** whenever a class is added to or removed from the hierarchy; visitors may lack access
to private members
C) It cannot accumulate state
D) It only works for trees

<details><summary>Answer</summary>

**B.** 📖 [Visitor](https://refactoring.guru/design-patterns/visitor).
</details>

**B6.** According to Refactoring.Guru, which is an advantage of Visitor?
A) Adding new elements is easy
B) Open/Closed for new **behaviour**; several versions of one behaviour gathered in one class; a visitor can accumulate
information while traversing a structure
C) No interface is needed
D) Access to private members

<details><summary>Answer</summary>

**B.** 📖 [Visitor](https://refactoring.guru/design-patterns/visitor).
</details>

**B7.** In Jimmy Bogard's post, which domain service is passed into a method of the `Fee` aggregate?
A) `IFeeRepository`
B) `IBalanceCalculator`, in `RecordPayment(amount, balanceCalculator)`, which calls `balanceCalculator.Calculate(this)`
C) `IPaymentGateway`
D) `ILogger`

<details><summary>Answer</summary>

**B.** Just like `order.Cancel(policy)` → `policy.Allows(this)`. 📖 [Bogard — double dispatch](https://lostechies.com/jimmybogard/2010/03/30/strengthening-your-domain-the-double-dispatch-pattern/).
</details>

**B8.** Why does Bogard reject "updating the balance outside `RecordPayment`"?
A) It is slow
B) It relies on the caller "remembering" to do it, so the model can be left in a half-done, invalid state
C) It cannot be tested
D) It violates SQL

<details><summary>Answer</summary>

**B.** 📖 [Bogard — double dispatch](https://lostechies.com/jimmybogard/2010/03/30/strengthening-your-domain-the-double-dispatch-pattern/).
</details>

**B9.** Which other option does Bogard also not choose?
A) A static method
B) Injecting services into the aggregate root through the DI container: in his view it causes many problems
C) Events
D) A stored procedure

<details><summary>Answer</summary>

**B.** 📖 [Bogard — double dispatch](https://lostechies.com/jimmybogard/2010/03/30/strengthening-your-domain-the-double-dispatch-pattern/).
</details>

**B10.** According to Khorikov, what are the three attributes of the "DDD trilemma"?
A) Speed, safety, simplicity
B) Domain model **completeness**, domain model **purity**, **performance**: you can usually have only two
C) Consistency, availability, partition tolerance
D) Cohesion, coupling, complexity

<details><summary>Answer</summary>

**B.** 📖 [Purity vs completeness](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/).
</details>

**B11.** Does passing `IUserRepository` (or a delegate that calls the DB) into `User.ChangeEmail` keep the model *pure*?
A) Yes, because it is an interface
B) No: the domain class still reaches the DB (an out-of-process dependency)
C) Yes, if it is async
D) It depends on the ORM

<details><summary>Answer</summary>

**B.** That is why the lab's policies only take data (`now`), never a repository. 📖 [Purity vs completeness](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/).
</details>

**B12.** When forced to choose, what does Khorikov recommend prioritising?
A) Completeness over purity
B) **Purity over completeness**: leave part of the decision in the controller/application (fragmented logic is "the
lesser evil")
C) Performance above all
D) Not choosing

<details><summary>Answer</summary>

**B.** Lab 09 (`UnpaidOrdersPolicy`) and Lab 26 both follow this. 📖 [Purity vs completeness](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/).
</details>
