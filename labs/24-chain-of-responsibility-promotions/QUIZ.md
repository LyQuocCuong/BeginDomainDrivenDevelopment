# Lab 24 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Why is the order in which discounts apply a **business rule** rather than an implementation detail?
A) The code runs faster
B) Changing the order changes what the customer pays (330,500 becomes 320,500 in the example), and accounting must
reconcile it with the invoice
C) EF Core requires it
D) Marketing likes it

<details><summary>Answer</summary>

**B.** 📖 🔍 "Order is a business rule".
</details>

**A2.** Gold 5% then a 10% coupon on a 1,000,000 VND order (no promotion): how much is the discount?
A) 150,000
B) 145,000 (50,000 + 10% of 950,000)
C) 100,000
D) 50,000

<details><summary>Answer</summary>

**B.** Each percentage applies to **what is left**. 📖 `Discounts_stack_each_percentage_on_what_is_left`.
</details>

**A3.** In the lab's Chain of Responsibility, **who** decides whether the next step runs?
A) `PricingService`
B) Each handler itself: it calls `Next(...)` or not
C) A `foreach` loop
D) Priority

<details><summary>Answer</summary>

**B.** 📖 🔍 the table of three approaches, 🛠️ Step 3.
</details>

**A4.** Which handler can **stop** the chain, and how?
A) `DiscountCap`, with an exception
B) `CouponRules`: it returns a failed `Result` (expired, below the minimum, `coupon.same_kind`) without calling `Next`
C) `MemberDiscount`
D) No handler

<details><summary>Answer</summary>

**B.** 📖 `A_refusal_stops_the_chain_nothing_after_it_runs`.
</details>

**A5.** Why is `CouponRules` **first** in the chain?
A) For looks
B) So an invalid coupon rejects the whole order **before** any discount is calculated
C) It is the fastest
D) Because of EF

<details><summary>Answer</summary>

**B.** 📖 the comment on `CouponRules`.
</details>

**A6.** Why is `DiscountCap` **last**?
A) Chance
B) The cap must see **every** discount to cut the total correctly at 50%
C) It returns errors
D) It uses `Remaining`

<details><summary>Answer</summary>

**B.** 📖 🎤 question 5.
</details>

**A7.** An order hits the 50% cap. What does `DiscountState` record?
A) It edits each discount line to add up to 50%
B) `Discount` = the cap, `CappedFrom` = the total before the cut, `Applied` keeps every line unchanged; the reason ends
with ", capped at 50%"
C) It deletes the last line
D) It reports an error

<details><summary>Answer</summary>

**B.** 📖 `The_cap_remembers_what_it_cut`.
</details>

**A8.** An order has two percentage coupons. What is the result?
A) The larger coupon wins
B) The error `coupon.same_kind`: at most one coupon of each kind per order
C) Both are added
D) Both are ignored

<details><summary>Answer</summary>

**B.** 📖 🎫 and the contract table.
</details>

**A9.** The coupon `GIAM50K` (50,000 VND off, no minimum) is used on a 40,000 VND order. How much is the discount?
A) 50,000
B) 40,000
C) 20,000: the coupon can take at most what is left (40,000), then the 50% cap cuts it to 20,000
D) 0

<details><summary>Answer</summary>

**C.** 📖 the "amount larger than the goods" row.
</details>

**A10.** Why is `DiscountState` an **immutable** record?
A) Speed
B) Each step returns a new state, so no handler can change an earlier step's decision, and tests can inspect the state
after each step
C) EF requires it
D) Records must be immutable

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 2.
</details>

**A11.** Which trap belongs to Chain of Responsibility but not to a Pipeline?
A) It cannot stop
B) A handler that forgets to call `Next` silently skips every step after it
C) It cannot be tested
D) It is slow

<details><summary>Answer</summary>

**B.** 📖 ⚖️ and 🧯.
</details>

**A12.** In the lab's hand-written rules engine, where does the running order live?
A) The declaration order
B) The `Priority` numbers (the engine sorts them), plus the `StopAfter` flag
C) The rule names
D) It is random

<details><summary>Answer</summary>

**B.** The list is deliberately declared out of order. 📖 `RulesEngineCalculator`.
</details>

**A13.** Break & Fix 1 swaps the percentage coupon and the fixed-amount coupon in `DiscountChain.Standard`. What happens?
A) No test turns red
B) The `chain` contract test is red (330,500 becomes 320,500), plus the chain-order test and the checkout test; `pipeline`
and `rules` stay green
C) A compile error
D) Only the integration tests are red

<details><summary>Answer</summary>

**B.** 📖 💥 scenario 1.
</details>

**A14.** Why is running **the same table** against the chain, the pipeline and the rules engine useful?
A) To have more tests
B) The table is the business rule. The design that drifts goes red by name, while the others prove the rule is still
right
C) To pick the fastest design
D) It is not useful

<details><summary>Answer</summary>

**B.** 📖 ⚖️ and 💥.
</details>

**A15.** How is the `couponCodes` field added to the API **without** breaking v1?
A) Rename `couponCode` to `couponCodes`
B) **Add** an optional field next to `couponCode` and merge both in the command. Old clients keep working
C) Create `/api/v2`
D) Require both to be sent

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 4.
</details>

**A16.** Which storage-layer bug did the lab uncover, and which test caught it?
A) A missing index
B) The `DiscountReason` column, `varchar(100)`, is too short for stacked reasons. Only the PostgreSQL integration test
catches it (`22001`)
C) A deadlock
D) No bug

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 5, 💥 scenario 3.
</details>

**A17.** When is a **Pipeline** a better choice than Chain of Responsibility?
A) When a step needs to stop the chain itself
B) When **every** step always runs in a fixed order and no step needs to decide in place of the loop
C) When the rules come from the DB
D) Never

<details><summary>Answer</summary>

**B.** 📖 ⚖️ "When to choose which".
</details>

**A18.** Why does `PricingService` still pass the "domain services are stateless" convention test while using a chain of
handlers?
A) The test is disabled
B) The chain is `static readonly`, built once and never changed. `PricingService` has no fields
C) The handlers are structs
D) Because of DI

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 3.
</details>

## Part B — From the 📚 links

**B1.** According to *Refactoring.Guru — Chain of Responsibility*, what is the pattern's intent?
A) Wrap an object to add behaviour
B) Pass a request along a chain of handlers. Each handler decides whether to process it or pass it on
C) Notify many subscribers
D) Build a complex object step by step

<details><summary>Answer</summary>

**B.** 📖 [Chain of Responsibility](https://refactoring.guru/design-patterns/chain-of-responsibility).
</details>

**B2.** According to Refactoring.Guru, which role usually holds the reference to the next handler and may pass on by
default?
A) Client
B) Base Handler (optional)
C) Concrete Handler
D) Mediator

<details><summary>Answer</summary>

**B.** 📖 [Chain of Responsibility](https://refactoring.guru/design-patterns/chain-of-responsibility).
</details>

**B3.** What is the only drawback this page lists for CoR?
A) It is slow
B) Some requests may end up unhandled (they go through the whole chain and no one takes them)
C) It violates Open/Closed
D) It is hard to read

<details><summary>Answer</summary>

**B.** 📖 [Chain of Responsibility](https://refactoring.guru/design-patterns/chain-of-responsibility).
</details>

**B4.** According to Refactoring.Guru, how do CoR and Decorator differ?
A) No difference
B) Their structure is similar, but a CoR handler may stop the chain at any point, while a decorator must not break the
flow
C) A decorator has only one method
D) CoR does not use recursion

<details><summary>Answer</summary>

**B.** 📖 [Chain of Responsibility](https://refactoring.guru/design-patterns/chain-of-responsibility).
</details>

**B5.** According to this page, must the client send the request to the **first** handler of the chain?
A) Yes, always
B) No: the request can be sent to any handler in the chain
C) Only the last handler
D) Only through a Mediator

<details><summary>Answer</summary>

**B.** 📖 [Chain of Responsibility](https://refactoring.guru/design-patterns/chain-of-responsibility).
</details>

**B6.** According to *ASP.NET Core Middleware*, what is a middleware that "short-circuits" (does not call `next`) called?
A) Branch middleware
B) Terminal middleware: it prevents later middleware from processing the request
C) Inline middleware
D) An endpoint

<details><summary>Answer</summary>

**B.** Static files are an example. 📖 [ASP.NET Core Middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/).
</details>

**B7.** According to the Middleware page, how does `Run` differ from `Use`?
A) No difference
B) `Run` has no `next` parameter. The first `Run` delegate always ends the pipeline; any `Use`/`Run` after it is never
called
C) `Run` runs in parallel
D) `Use` is only for static files

<details><summary>Answer</summary>

**B.** 📖 [ASP.NET Core Middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/).
</details>

**B8.** What does the Middleware page say about middleware **order**?
A) It does not matter
B) The order they are added decides the order they are called (responses go the reverse way), and it matters for
security, performance and functionality
C) The framework sorts them
D) It only matters for logging

<details><summary>Answer</summary>

**B.** Just like the lab's *Discount Order*. 📖 [ASP.NET Core Middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/).
</details>

**B9.** According to the Middleware page, how does `UseWhen` differ from `MapWhen`?
A) No difference
B) A `UseWhen` branch rejoins the main pipeline if it contains no terminal middleware; `MapWhen` does not
C) `UseWhen` only matches on path
D) `MapWhen` runs after the endpoint

<details><summary>Answer</summary>

**B.** 📖 [ASP.NET Core Middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/).
</details>

**B10.** According to *Fowler — Rules Engine*, what computational model is behind most rules engines?
A) The actor model
B) A Production Rule System: a set of rules, each with a condition and an action (like a series of if-thens)
C) Event sourcing
D) Map-reduce

<details><summary>Answer</summary>

**B.** 📖 [Rules Engine](https://martinfowler.com/bliki/RulesEngine.html).
</details>

**B11.** How does Fowler rate the promise that "business people will write the rules themselves"?
A) It always succeeds
B) It sounds plausible but rarely comes true
C) It only needs training
D) He does not mention it

<details><summary>Answer</summary>

**B.** 📖 [Rules Engine](https://martinfowler.com/bliki/RulesEngine.html).
</details>

**B12.** What does Fowler advise about **chaining** (one rule changing state so that another rule matches)?
A) Use it as much as possible
B) Be very careful: limit it or avoid it altogether, because it is very hard to reason about and debug
C) It is mandatory
D) Only use it in tests

<details><summary>Answer</summary>

**B.** The lab does not let any rule trigger another either. 📖 [Rules Engine](https://martinfowler.com/bliki/RulesEngine.html).
</details>
