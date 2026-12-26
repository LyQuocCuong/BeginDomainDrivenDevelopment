# Lab 37 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Cancelling 1 000 orders one by one took 4.6 s; in chunks of 100 it took 0.5 s. What changed?
A) The domain model was skipped
B) The number of round trips to the database: 2 000 commands became 20, with the same domain code and the same events
C) The orders were cancelled in parallel
D) The domain events were switched off

<details><summary>Answer</summary>

**B.** 📖 🔍 "What is slow?" (the first table).
</details>

**A2.** Which question decides first between chunks of aggregates and one `UPDATE`?
A) Does anybody need to know that EACH item changed?
B) How many developers know SQL?
C) Is the table larger than a million rows?
D) Is the database PostgreSQL?

<details><summary>Answer</summary>

**A.** If somebody reacts to each change, the events are needed, so the aggregates are too. 📖 🔍 "Three levels".
</details>

**A3.** Why does cancelling overdue orders NOT use `ExecuteUpdate` in this lab?
A) `ExecuteUpdate` cannot change an enum column
B) PostgreSQL would lock the whole table
C) The 24-hour rule cannot be written in SQL
D) Every cancelled order must raise `OrderCancelled`, or the saga never releases its stock

<details><summary>Answer</summary>

**D.** 📖 💥 1.
</details>

**A4.** Why IS `ExecuteUpdate` right for archiving old orders?
A) Archiving is less important than cancelling
B) Archived orders have no aggregate
C) Nobody reacts to an archived order, and the whole rule can be written as one WHERE
D) The table has no concurrency token

<details><summary>Answer</summary>

**C.** 📖 🔍 "Three levels"; 🛠️ step 3.
</details>

**A5.** What is wrong here?

```csharp
foreach (var id in ids)
{
    var order = await orders.GetAsync(id, ct);
    order.Cancel(policy);
    await unitOfWork.SaveChangesAsync(ct);
}
```
A) The policy must be created inside the loop
B) It is correct, but costs one SELECT and one transaction per order
C) `Cancel` may not be called on several orders
D) `SaveChangesAsync` ignores all but the first order

<details><summary>Answer</summary>

**B.** This was Lab 36. The behaviour is right; only the number of round trips is not. 📖 🛠️ step 1.
</details>

**A6.** Saving 100 orders in one transaction bends "one transaction, one aggregate". Why is it acceptable here?
A) The rule only applies to event sourcing
B) PostgreSQL commits each row separately anyway
C) No invariant spans the orders: the chunk is only a cheaper way to do 100 independent things
D) The orders belong to one customer

<details><summary>Answer</summary>

**C.** 📖 🔍 the section on Lab 09's rule.
</details>

**A7.** One order of a chunk is paid by its customer while the job runs. What happens in `solution/`?
A) The chunk is rolled back and its orders are sent again one by one; the policy then refuses only the paid one
B) The payment is overwritten
C) The job stops and an operator must restart it
D) The 99 other orders wait for the next run

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 2.
</details>

**A8.** Why does the retry send the whole command again instead of calling `SaveChanges` a second time?
A) `SaveChanges` can only be called once per process
B) It is faster
C) The outbox forbids a second save
D) The decision must be made again on fresh data

<details><summary>Answer</summary>

**D.** Lab 18's rule. 📖 🛠️ step 2.
</details>

**A9.** A chunk fails with `validation.failed`. What does `SendInChunksAsync` do?
A) It retries item by item
B) It records the failure and goes on: the same command would get the same answer
C) It retries the chunk three times
D) It throws and stops the job

<details><summary>Answer</summary>

**B.** Only a conflict is worth a second try. 📖 🛠️ step 2.
</details>

**A10.** Why does every chunk run in its own DI scope?
A) Scopes make queries run in parallel
B) The dispatcher is a singleton and cannot have two scopes
C) After a failed save the change tracker still holds the failed changes, so every later save would fail as well
D) PostgreSQL allows one transaction per scope

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 1; 💥 4.
</details>

**A11.** How does the lab avoid writing the archive rule twice?
A) The rule is a `Specification` with an expression: compiled in memory, translated to WHERE by EF Core
B) A trigger in the database enforces it
C) The SQL is generated from the README
D) The rule exists only in SQL

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 3.
</details>

**A12.** You must write a bulk rule by hand in SQL. What protects you from drift?
A) A comment next to the SQL
B) A code review once a year
C) Running the SQL inside a transaction
D) A test that sends the same orders, boundary values included, through SQL and through the domain and compares the results

<details><summary>Answer</summary>

**D.** 📖 💥 2.
</details>

**A13.** The marketplace file is streamed with COPY into a staging table, not into `Orders`. Why?
A) COPY cannot write to a table with an index
B) A row of the file is not an order yet: the domain makes the orders afterwards, so no invariant is skipped
C) The `Orders` table is in another database
D) COPY only supports text columns

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 4.
</details>

**A14.** Why does an imported order raise `MarketplaceOrderImported` instead of `OrderPlaced`?
A) `OrderPlaced` cannot carry a price
B) Inventory must not hear of imported orders
C) It is a different fact: the reactions to `OrderPlaced` would send thousands of e-mails and clear carts
D) Two orders may not raise the same event type

<details><summary>Answer</summary>

**C.** Inventory still hears of it, through the integration event. 📖 🛠️ step 4.
</details>

**A15.** The import already asks which orders it has. Why is there a unique index too?
A) The index makes the question faster, nothing more
B) EF Core requires one unique index per table
C) It keeps rejected rows out of the staging table
D) Another import can store the same order between that question and our commit

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 4.
</details>

**A16.** When a row is imported, when is its status saved?
A) In the same transaction as the order made from it
B) Before the order, in its own transaction
C) After the whole file is done
D) Never: it is computed from the logs

<details><summary>Answer</summary>

**A.** So an import that stopped halfway continues without doubling. 📖 🛠️ step 4.
</details>

**A17.** EF Core's log showed 2 commands per chunk, but PostgreSQL received about 100. Where did the others come from?
A) EF Core hides failed commands
B) The health check
C) Wolverine's outbox wrote each message with an INSERT of its own, past EF Core
D) Lazy loading of the order lines

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 5; 💥 5.
</details>

**A18.** Why do the tests assert the number of commands and not the time?
A) xUnit cannot measure time
B) The count is the same on every machine; the time is not
C) Time does not matter to users
D) Counting is required by Testcontainers

<details><summary>Answer</summary>

**B.** 📖 🔭.
</details>

## Part B — From the 📚 links

**B1.** According to Khorikov, what is the price of updating in bulk with raw SQL?
A) It is slower than updating one by one
B) It cannot run in a transaction
C) It works only with NHibernate
D) The rule that selects the rows is duplicated, once in SQL and once in C#

<details><summary>Answer</summary>

**D.** 📚 Khorikov, [DDD and bulk operations](https://enterprisecraftsmanship.com/posts/ddd-bulk-operations/).
</details>

**B2.** Which approach does Khorikov call probably still the better option for most projects?
A) Raw SQL; Specification + Command pays off for complex logic that is reused
B) Always updating sequentially
C) Moving the logic to stored procedures
D) Event sourcing

<details><summary>Answer</summary>

**A.** 📚 Khorikov, [DDD and bulk operations](https://enterprisecraftsmanship.com/posts/ddd-bulk-operations/).
</details>

**B3.** Why may a user create a batch of aggregates in one transaction, according to Vernon?
A) Because batches are always small
B) Because the database checks the invariants
C) Each aggregate protects its own invariants, so creating them together is no different from creating them one at a time
D) Because the aggregates share one root

<details><summary>Answer</summary>

**C.** The first of his four reasons: user-interface convenience. 📚 Vernon, [Reasons to Break the Rules](https://www.informit.com/articles/article.aspx?p=2020371&seqNum=6).
</details>

**B4.** Which of these is NOT one of Vernon's four reasons to break the rules?
A) There is no technical mechanism for eventual consistency
B) The team finds eventual consistency hard to explain
C) A global (two-phase commit) transaction is mandated
D) Query performance

<details><summary>Answer</summary>

**B.** He also warns against looking for excuses. 📚 Vernon, [Reasons to Break the Rules](https://www.informit.com/articles/article.aspx?p=2020371&seqNum=6).
</details>

**B5.** What happens to an entity that is already tracked when `ExecuteUpdate` changes its row?
A) Nothing: the tracked instance keeps its old values
B) It is refreshed from the database
C) It is detached
D) `ExecuteUpdate` throws

<details><summary>Answer</summary>

**A.** `ExecuteUpdate` does not use the change tracker. 📚 EF Core, [ExecuteUpdate and ExecuteDelete](https://learn.microsoft.com/en-us/ef/core/saving/execute-insert-update-delete).
</details>

**B6.** How do you get concurrency control with `ExecuteUpdate`?
A) It is automatic when the entity has a row version
B) By calling `SaveChanges` afterwards
C) It is impossible
D) You put the condition in `Where` yourself and look at the number of rows affected

<details><summary>Answer</summary>

**D.** 📚 EF Core, [ExecuteUpdate and ExecuteDelete](https://learn.microsoft.com/en-us/ef/core/saving/execute-insert-update-delete).
</details>

**B7.** How does EF Core send 100 modified entities when `SaveChanges` is called?
A) One round trip per entity
B) It groups the statements into batches, so there are far fewer round trips than statements
C) As one `UPDATE … WHERE` statement
D) With COPY

<details><summary>Answer</summary>

**B.** 📚 EF Core, [Efficient Updating](https://learn.microsoft.com/en-us/ef/core/performance/efficient-updating).
</details>

**B8.** What happens if you never call `Complete` on Npgsql's binary importer?
A) The rows are committed on dispose
B) The rows are committed one by one
C) The import is rolled back when the importer is disposed
D) The connection waits for ever

<details><summary>Answer</summary>

**C.** 📚 Npgsql, [COPY](https://www.npgsql.org/doc/copy.html).
</details>

**B9.** What does PostgreSQL's manual say about COPY compared with many prepared INSERTs in one transaction?
A) COPY is almost always faster
B) They are equally fast
C) Prepared INSERTs are faster
D) COPY is faster only without a transaction

<details><summary>Answer</summary>

**A.** 📚 PostgreSQL, [Populating a Database](https://www.postgresql.org/docs/current/populate.html), 14.4.2.
</details>

**B10.** By default, what does COPY FROM do at the first bad row?
A) It skips the row and goes on
B) It writes the row with NULLs
C) It stops with an error; rows already written are invisible but still take disk space until a VACUUM
D) It commits the rows before it

<details><summary>Answer</summary>

**C.** 📚 PostgreSQL, [COPY](https://www.postgresql.org/docs/current/sql-copy.html), ON_ERROR and Notes.
</details>

**B11.** In READ COMMITTED, an `UPDATE` finds a row that another transaction has just changed. What happens after that transaction commits?
A) The update fails with a serialization error
B) The update overwrites the row in any case
C) The row is always skipped
D) The WHERE is evaluated again on the new version of the row, and the update applies only if it still matches

<details><summary>Answer</summary>

**D.** That is why archiving with a WHERE is safe. 📚 PostgreSQL, [Transaction Isolation](https://www.postgresql.org/docs/current/transaction-iso.html), Read Committed.
</details>

**B12.** What does Wolverine's guide say `MapWolverineEnvelopeStorage` changes?
A) Messages are sent before the commit
B) Messages are persisted through EF Core, so they take part in its command batching instead of separate round trips
C) The outbox moves to RabbitMQ
D) Messages are no longer durable

<details><summary>Answer</summary>

**B.** 📚 Wolverine, [Transactional Inbox and Outbox with EF Core](https://wolverinefx.net/guide/durability/efcore/outbox-and-inbox.html).
</details>
