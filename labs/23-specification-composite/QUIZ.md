# Lab 23 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** What worries Tuấn when the WELCOME-VIP rule is written once as an `if` at checkout and once in LINQ for the
customer-count screen?
A) It runs slowly
B) The two copies will drift apart, so Marketing announces it to one group of customers while checkout discounts another
C) It cannot be tested
D) It violates the dependency rule

<details><summary>Answer</summary>

**B.** 📖 🎫 and 🔍 "Business rules scattered and duplicated".
</details>

**A2.** What is the core idea of a Specification?
A) Each entity validates itself
B) Separate the description of "how to match" from the object being checked
C) Replace the repository
D) Store rules in the database

<details><summary>Answer</summary>

**B.** 📖 🔍.
</details>

**A3.** In the lab, `PricingService` calls `promotion.AppliesTo(candidate)` at checkout. Which use of a Specification is
that?
A) Selection
B) Validation
C) Building to order
D) Subsumption

<details><summary>Answer</summary>

**B.** It checks **one** object in memory. 📖 🔍 the table of 3 uses.
</details>

**A4.** `GET /api/v1/promotions/welcome-vip/audience` counts customers with a spec. Which use is that?
A) Validation
B) Selection
C) Building to order
D) Composite

<details><summary>Answer</summary>

**B.** 📖 🔍 and 🛠️ Step 5.
</details>

**A5.** Why does `Specification<T>` declare `ToExpression()` as abstract, while `IsSatisfiedBy` only compiles that
expression?
A) Expressions are faster than Funcs
B) Only an Expression can be translated to SQL by EF Core, and it can still be compiled for in-memory use. One rule runs
in both places
C) Funcs cannot be used in C# 14
D) To have a `Description`

<details><summary>Answer</summary>

**B.** 📖 🔍 the `Expression` or `Func` table.
</details>

**A6.** What happens if you combine `And` with `Expression.AndAlso(left.Body, right.Body)` and nothing else?
A) It works
B) The tree has two different parameters: `Compile()` throws "variable … referenced from scope '', but it is not
defined", and EF cannot translate it
C) A C# compile error
D) It only breaks for `Or`

<details><summary>Answer</summary>

**B.** You must use `ReplaceParameter`. 📖 🛠️ Step 1, 🧯.
</details>

**A7.** What does `SpecificationTests` check about the **shape** of a composite's tree?
A) It has exactly 3 nodes
B) It has a single parameter and no `InvocationExpression`
C) It has no constants
D) It has a `Description`

<details><summary>Answer</summary>

**B.** 📖 🔭.
</details>

**A8.** In SF-2301's rule tree, what role do `HasTier`, `IsFirstTimeBuyer` and `SubtotalOver` play?
A) Composite
B) Leaf: small named rules that can be tested on their own
C) Client
D) Decorator

<details><summary>Answer</summary>

**B.** 📖 🔍 "Composite: a big rule = a tree of small rules".
</details>

**A9.** How is `IsVipMember` built in the solution?
A) `c => c.Tier >= MembershipTier.Gold`
B) Filter `MembershipTier.All` with `>=` **in C#**, turn each tier into a `HasTier`, then combine them with `Or`
C) A hand-written SQL statement
D) `c => c.Tier.Value >= 2`

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 2.
</details>

**A10.** Break & Fix 2: what happens when `c => c.Tier >= LowestVipTier` runs on PostgreSQL?
A) EF throws "could not be translated"
B) EF generates `WHERE "Tier" >= 'Gold'`. PostgreSQL compares the names alphabetically, so Regular and Silver slip in
too: wrong results, no exception
C) The same as in memory
D) It returns 0

<details><summary>Answer</summary>

**B.** The integration test reports `should be 2 but was 5`. 📖 💥 scenario 2.
</details>

**A11.** Break & Fix 1: what does `db.Customers.AsNoTracking().Count(specification.IsSatisfiedBy)` produce?
A) A compile error
B) EF throws a translation error
C) The **right** count, but `Enumerable.Count` runs and EF loads the whole `Customers` table into memory. Only a test
that checks the SQL catches it
D) A wrong count

<details><summary>Answer</summary>

**C.** 📖 💥 scenario 1.
</details>

**A12.** Why does `Promotion` separate `Audience` (about the customer) from `Eligibility` (the full rule)?
A) For looks
B) The order subtotal only exists at checkout, so it cannot be counted in SQL. The customer part can run on the
`Customers` table, and that same object sits inside `Eligibility`
C) EF does not support `And`
D) For Lab 24 to use

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 3.
</details>

**A13.** What is `Specification<T>.For<TOuter>(part)` for?
A) Looping over a list
B) Reusing a spec on a **part** of the candidate, for example turning a `Specification<Customer>` into a
`Specification<PromotionCandidate>` via `c => c.Customer`
C) Translating to SQL
D) Renaming the spec

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 1.
</details>

**A14.** Does an order of exactly **500,000 VND** from a Gold customer get WELCOME-VIP?
A) Yes
B) No: the ticket says "over 500k", so `SubtotalOver` uses `>` and the decision table has a row for this boundary
C) It depends on the coupon
D) Yes if it is a first purchase

<details><summary>Answer</summary>

**B.** 📖 🔭 and `WelcomeVipPromotionTests`.
</details>

**A15.** A Gold customer with 3 paid orders places a 1,000,000 VND order with no coupon. What is the discount and the
reason?
A) 50,000 VND, "Gold member 5%"
B) 100,000 VND, "Promotion WELCOME-VIP" (discounts do not stack; the best one wins)
C) 150,000 VND, both
D) 0

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 4.
</details>

**A16.** Why do `Quote` / `Order.Place` now take a `Customer` instead of a `MembershipTier`?
A) So Order can modify Customer
B) The promotion rule needs the **purchase history** (`PaidOrders`), not just the tier. Order only reads Customer through
a domain service, and the two aggregates are still saved separately
C) EF requires it
D) A smart enum cannot be passed

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 4.
</details>

**A17.** Why is the audience counted through `ICustomerReadModel` rather than `ICustomerRepository`?
A) The repository has no async
B) The convention from Lab 17 (with an architecture test): query handlers do not use repositories. Specs work on the
read side too
C) The read model is faster
D) No reason

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 5.
</details>

**A18.** When should you **not** build a Specification?
A) When the rule has AND/OR
B) When the rule is used in one place, rarely changes, and never needs to run in SQL. An `if` is enough
C) When EF Core is in use
D) When Marketing is involved

<details><summary>Answer</summary>

**B.** 📖 ⚖️ "When to choose which".
</details>

## Part B — From the 📚 links

**B1.** According to *Evans & Fowler — Specifications*, what are the three uses of a Specification?
A) Create, Read, Update
B) Selection, Validation, Building (construction) to order
C) Query, Command, Event
D) Filter, Sort, Page

<details><summary>Answer</summary>

**B.** 📖 [Specifications (PDF)](https://martinfowler.com/apsupp/spec.pdf).
</details>

**B2.** The paper describes the **Hard Coded Specification** as essentially which Gang of Four pattern?
A) Observer
B) Strategy
C) Singleton
D) Adapter

<details><summary>Answer</summary>

**B.** Each rule is a piece of code (a subclass). 📖 [Specifications (PDF)](https://martinfowler.com/apsupp/spec.pdf).
</details>

**B3.** According to the paper, which pattern does the Composite Specification use to "take the middle path" between
hard-coded and parameterized?
A) Interpreter: the programmer supplies the basic elements and how to combine them, and users assemble them
B) Visitor
C) Proxy
D) Builder

<details><summary>Answer</summary>

**A.** 📖 [Specifications (PDF)](https://martinfowler.com/apsupp/spec.pdf).
</details>

**B4.** What is **subsumption** in the paper?
A) Merging two tables
B) Comparing two specifications to tell whether satisfying one implies satisfying the other (`isGeneralizationOf`)
C) Deleting duplicate specs
D) Caching results

<details><summary>Answer</summary>

**B.** The paper says it fits the Composite Specification especially well. 📖 [Specifications (PDF)](https://martinfowler.com/apsupp/spec.pdf).
</details>

**B5.** According to the paper, what is the main drawback of the **Parameterized Specification**?
A) It does not run at runtime
B) Only the existing parameters can be changed. New parameters need new code, and many parameters make it hard to code
and hard to use
C) It cannot be tested
D) It is slow

<details><summary>Answer</summary>

**B.** 📖 [Specifications (PDF)](https://martinfowler.com/apsupp/spec.pdf).
</details>

**B6.** According to *Khorikov — Specification pattern: C# implementation*, why is `GenericSpecification<T>` (wrapping
an arbitrary expression) "bad practice"?
A) It is slow
B) It is just a box for whatever the client passes in, and holds no domain knowledge of its own
C) It does not compile
D) EF does not support generics

<details><summary>Answer</summary>

**B.** 📖 [Khorikov](https://enterprisecraftsmanship.com/posts/specification-pattern-c-implementation/).
</details>

**B7.** Which return type does Khorikov recommend for repositories?
A) `IQueryable<T>`, for flexibility
B) Not `IQueryable<T>` (it leaks DB concepts and breaks DRY), but `IReadOnlyList` / `IReadOnlyCollection`
C) `dynamic`
D) `DataTable`

<details><summary>Answer</summary>

**B.** 📖 [Khorikov](https://enterprisecraftsmanship.com/posts/specification-pattern-c-implementation/).
</details>

**B8.** In Khorikov's recommended implementation, how is `IsSatisfiedBy` written?
A) Abstract, each spec writes its own
B) Non-virtual: compile `ToExpression()` and invoke the delegate with the entity
C) It calls the database
D) Using reflection

<details><summary>Answer</summary>

**B.** The same as the lab, except the lab caches the compiled delegate. 📖 [Khorikov](https://enterprisecraftsmanship.com/posts/specification-pattern-c-implementation/).
</details>

**B9.** According to *Refactoring.Guru — Composite*, what are the three main roles (besides the Client)?
A) Subject, Observer, Event
B) Component, Leaf, Container (also called composite)
C) Context, Strategy, Factory
D) Handler, Chain, Request

<details><summary>Answer</summary>

**B.** 📖 [Composite](https://refactoring.guru/design-patterns/composite).
</details>

**B10.** According to Refactoring.Guru, what is a drawback of Composite?
A) It cannot recurse
B) It can be hard to provide a common interface for classes whose functionality differs too much
C) It violates Open/Closed
D) It only works for UI

<details><summary>Answer</summary>

**B.** 📖 [Composite](https://refactoring.guru/design-patterns/composite).
</details>

**B11.** According to *EF Core — Client vs. Server Evaluation*, what does EF do when an expression in `Where` cannot be
translated to SQL?
A) Silently loads all the data and filters on the client
B) Throws at runtime, because client evaluation there could pull the whole data set into memory
C) Ignores the condition
D) Logs a warning and carries on

<details><summary>Answer</summary>

**B.** Only the **top-level projection** (the final `Select`) may be evaluated on the client. 📖 [Client vs. Server Evaluation](https://learn.microsoft.com/en-us/ef/core/querying/client-eval).
</details>

**B12.** According to the same page, how do you evaluate on the client **on purpose** (small data, an operator that
cannot be translated)?
A) Set `ClientEvaluation = true`
B) Call `AsEnumerable` / `ToList` (or `AsAsyncEnumerable` / `ToListAsync`) before the untranslatable part
C) Use `FromSql`
D) It is impossible

<details><summary>Answer</summary>

**B.** That is also why the `Func` (scenario 1) throws nothing: it has already fallen through to LINQ to Objects. 📖 [Client vs. Server Evaluation](https://learn.microsoft.com/en-us/ef/core/querying/client-eval).
</details>
