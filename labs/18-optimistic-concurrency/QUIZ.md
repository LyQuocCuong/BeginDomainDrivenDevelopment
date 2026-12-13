# Lab 18 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** `Order.Refund` is correct, so why was the order refunded twice in the ticket?
A) The domain code is wrong
B) Each request has its own instance, reading the same old version; an invariant only holds within one instance
C) Money rounds wrongly
D) A missing validator

<details><summary>Answer</summary>

**B.** 📖 🔍 *An invariant holds within ONE instance*.
</details>

**A2.** What is the phenomenon in the ticket called?
A) Dirty read
B) Phantom read
C) Lost update
D) Deadlock

<details><summary>Answer</summary>

**C.** 📖 🔍.
</details>

**A3.** What is PostgreSQL's `xmin`?
A) A system column holding the id of the transaction that last wrote the row — it changes on every write
B) A column added by EF
C) The table's smallest value
D) The primary key

<details><summary>Answer</summary>

**A.** 📖 🔍 *Optimistic concurrency*.
</details>

**A4.** How does the lab map the version?
A) Add `public uint Version` to `Order`
B) Add a new `Version` column
C) `[Timestamp]` on the domain
D) A shadow property `Property<uint>("Version").IsRowVersion()` → `xmin`; the domain knows nothing

<details><summary>Answer</summary>

**D.** 📖 🔍.
</details>

**A5.** Does the `AddOrderRefunds` migration create a column for the version?
A) Yes, a `Version` column
B) No — Npgsql skips `xmin` because the system column already exists
C) Yes, an int `xmin` column
D) It must be written by hand

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 2*.
</details>

**A6.** What extra condition does the UPDATE statement have?
A) `AND xmin = @original` — 0 rows affected means someone wrote first
B) `FOR UPDATE`
C) `LIMIT 1`
D) None

<details><summary>Answer</summary>

**A.** 📖 🔍; 🔭.
</details>

**A7.** Who knows about `DbUpdateConcurrencyException`?
A) The Domain
B) The Application
C) Only Infrastructure (`EfUnitOfWork`), which translates it into `ConcurrencyConflictException`
D) The Api

<details><summary>Answer</summary>

**C.** 📖 🔍 the *Who does what* table.
</details>

**A8.** What does the losing request get from the API?
A) 500
B) 409 `concurrency.conflict`
C) 404
D) 204

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 4*.
</details>

**A9.** Why doesn't the losing request send money?
A) The gateway checks it
B) The event is stored
C) It throws at the commit step, so it never reaches the event-dispatch step (dispatch after commit, Lab 16)
D) Luck

<details><summary>Answer</summary>

**C.** 📖 🛠️ *Step 3*.
</details>

**A10.** A **sequential** second refund exceeds what is left. Which error?
A) `order.refund_exceeds_paid` — the invariant catches it because it reads fresh data
B) `concurrency.conflict`
C) 500
D) Success

<details><summary>Answer</summary>

**A.** 📖 🔭.
</details>

**A11.** The Break & Fix "fetch the new version and SaveChanges again" is which strategy?
A) Store wins
B) Merge
C) Pessimistic lock
D) Client wins — it overwrites the other person's data, and the lost update is back

<details><summary>Answer</summary>

**D.** 📖 💥.
</details>

**A12.** When is an automatic retry safe?
A) When calling `SaveChanges` again
B) When rerunning **the whole use case** in a new scope (a new DbContext), so the invariant is checked on fresh data
C) Never
D) When the token is turned off

<details><summary>Answer</summary>

**B.** Test `After_a_conflict_running_the_use_case_again_on_fresh_data_re_checks_the_invariant`.
</details>

**A13.** Where does `ConcurrencyConflictBehavior` sit in the pipeline?
A) Outermost
B) Before Logging
C) Innermost: `Logging(Validation(Concurrency(handler)))`
D) Not in the pipeline

<details><summary>Answer</summary>

**C.** 📖 🛠️ *Step 4*.
</details>

**A14.** Why does the lab choose optimistic over pessimistic?
A) Conflicts are rare but must be detected; a web app should not lock/wait/deadlock
B) PostgreSQL has no locks
C) EF does not support locks
D) Optimistic needs no tests

<details><summary>Answer</summary>

**A.** 📖 ⚖️.
</details>

**A15.** Why does the migration have an `UPDATE "Orders" SET "RefundedCurrency" = "Currency"` step?
A) For looks
B) Npgsql requires it
C) To create an index
D) Old orders would have the currency `""`, and `Currency.FromCode("")` throws on load

<details><summary>Answer</summary>

**D.** 📖 🛠️ *Step 2*; 🧯.
</details>

**A16.** How does the test simulate two overlapping agents deterministically (not relying on luck)?
A) Run `Task.WhenAll` many times
B) Scope A loads the order first; scope B refunds and commits; then A refunds on the version it loaded
C) Random sleeps
D) Two databases

<details><summary>Answer</summary>

**B.** Test `Two_agents_refunding_at_once_send_the_money_back_only_once`.
</details>

**A17.** Is saving twice in a row from **the same** DbContext a conflict?
A) Yes
B) No — after each save EF reads back the new `xmin` (`RETURNING xmin`)
C) Depends on luck
D) Only the first time

<details><summary>Answer</summary>

**B.** Test `Saving_twice_in_a_row_from_the_same_context_is_not_a_conflict`.
</details>

**A18.** What status does a fully refunded order have, and can it be cancelled?
A) `Cancelled`; yes
B) `Paid`; yes
C) `Refunded`; no (`order.already_paid`)
D) `Shipped`

<details><summary>Answer</summary>

**C.** Test `A_refunded_order_cannot_be_cancelled`.
</details>

## Part B — From the 📚 links

**B1.** According to *EF Core — Handling concurrency conflicts*, what does EF Core's optimistic concurrency assume?
A) Conflicts are relatively rare; no locks, and the save fails if the data changed after it was read
B) Conflicts are frequent
C) You must lock before reading
D) There are never conflicts

<details><summary>Answer</summary>

**A.** 📖 [Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency).
</details>

**B2.** Same page: what happens when the UPDATE affects 0 rows?
A) EF ignores it
B) EF retries
C) `SaveChanges` throws `DbUpdateConcurrencyException`
D) EF inserts a new row

<details><summary>Answer</summary>

**C.** 📖 [Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency).
</details>

**B3.** Same page: what does an **application-managed** concurrency token (`IsConcurrencyToken`) require?
A) Nothing
B) The application must assign a new value on every save (for example `Version = Guid.NewGuid()`)
C) The DB increments it
D) It is SQLite-only

<details><summary>Answer</summary>

**B.** 📖 [Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency) — *Application-managed concurrency tokens*.
</details>

**B4.** Same page: what are the three sets of values when resolving a conflict?
A) Old, new, merged
B) Client, server, cache
C) Current (what the app wants to write), original (when it was read), database (what is stored now)
D) Insert, update, delete

<details><summary>Answer</summary>

**C.** 📖 [Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency) — *Resolving concurrency conflicts*.
</details>

**B5.** Same page: which operation **usually does not** cause a concurrency exception?
A) Insert
B) Update
C) Delete
D) All three do

<details><summary>Answer</summary>

**A.** 📖 [Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency).
</details>

**B6.** Same page: which options for handling a conflict are listed?
A) Only retry
B) Tell the user, retry automatically, or merge
C) Only overwrite
D) Delete the data

<details><summary>Answer</summary>

**B.** 📖 [Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency).
</details>

**B7.** Same page: what is the drawback of using an isolation level (repeatable read/serializable) instead of a token?
A) The transaction must span the whole operation, so it must be kept short
B) It does not run on PostgreSQL
C) It cannot detect conflicts
D) It needs an extra column

<details><summary>Answer</summary>

**A.** 📖 [Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency) — *Using isolation levels*.
</details>

**B8.** According to the Npgsql docs, why use `xmin` as the concurrency token?
A) It is the primary key
B) PostgreSQL has no auto-updating "last modified" column; `xmin` holds the id of the last updating transaction
C) EF requires it
D) It is faster than a Guid

<details><summary>Answer</summary>

**B.** 📖 [Npgsql — Concurrency tokens](https://www.npgsql.org/efcore/modeling/concurrency.html).
</details>

**B9.** Same page: how do you map `xmin`?
A) A `string` property with `HasColumnName("xmin")`
B) `IsConcurrencyToken` on a Guid is mandatory
C) A `uint` property with `[Timestamp]` or `.IsRowVersion()`
D) It cannot be mapped

<details><summary>Answer</summary>

**C.** 📖 [Npgsql — Concurrency tokens](https://www.npgsql.org/efcore/modeling/concurrency.html).
</details>

**B10.** Same page: from Npgsql 11.0, how are serialization failures (40001) and deadlocks (40P01) during SaveChanges
reported?
A) A `PostgresException` directly
B) A `TimeoutException`
C) They are swallowed
D) A `DbUpdateConcurrencyException` (the original PostgresException is the inner exception)

<details><summary>Answer</summary>

**D.** 📖 [Npgsql — Concurrency tokens](https://www.npgsql.org/efcore/modeling/concurrency.html) — *Database concurrency failures*.
</details>

**B11.** According to Fowler, when does Optimistic Offline Lock detect a conflict?
A) When the user starts editing
B) During a check before commit (pre-commit validation)
C) Every second
D) After the commit

<details><summary>Answer</summary>

**B.** 📖 [Optimistic Offline Lock](https://martinfowler.com/eaaCatalog/optimisticOfflineLock.html).
</details>

**B12.** Same page: compared with Pessimistic Offline Lock, when does optimistic fit?
A) When the chance of conflict is low — it lets several people work on the same data at once
B) When conflicts are very frequent
C) With a single user only
D) Never

<details><summary>Answer</summary>

**A.** 📖 [Optimistic Offline Lock](https://martinfowler.com/eaaCatalog/optimisticOfflineLock.html).
</details>
