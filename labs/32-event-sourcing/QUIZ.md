# Lab 32 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** What was the root problem behind the accountant's question "why is the stock of CASE-01 7?"
A) Inventory stored only the CURRENT state (OnHand overwritten on every change); the reasons were lost at each write, and a manual UPDATE had erased a mistake and its fix
B) RabbitMQ lost the receipts
C) The warehouse never counted
D) The stock number was wrong

<details><summary>Answer</summary>

**A.** 📖 🎫 and 🔍 "Storing state stores the result and forgets the cause".
</details>

**A2.** In this lab, what is the source of truth for a StockItem?
A) Its stream of events in Marten (inventory.mt_events); OnHand, Reserved and Available are the FOLD of those events
B) The inventory."StockItems" table
C) The read model of Lab 17
D) The snapshot document

<details><summary>Answer</summary>

**A.** 📖 🛠️ overview; 🎤 1.
</details>

**A3.** How are streams identified?
A) One stream per SKU, keyed by the SKU string itself (`StreamIdentity.AsString`, e.g. "IP16-128")
B) One stream per order
C) One stream for all of Inventory
D) One stream per day

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 4; 🎤 4.
</details>

**A4.** In `EventSourcedAggregate`, what does `Raise(e)` do?
A) Only adds e to a list; the state is changed separately
B) Saves e immediately to PostgreSQL
C) Applies e to the state, increments Version and keeps e as pending, for the unit of work to append
D) Publishes e to RabbitMQ

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 1.
</details>

**A5.** What is `PersistedVersion` used for?
A) Sorting events
B) It is the version the stream had when the aggregate was loaded (Version minus pending events): the EXPECTED version checked when the new events are appended
C) Choosing the snapshot table
D) Logging

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 1 and step 3.
</details>

**A6.** Why must `Apply(StockReceived)` NOT write `OnHand += new Quantity(e.Quantity).Value`?
A) Quantity enforces TODAY's rule (at most 999). A receipt of 1 200 recorded before that rule existed would throw on replay, and the stream could never be loaded again
B) Performance
C) It would double the stock
D) Quantity is not serializable

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 2; 💥 3; test `Yesterdays_facts_replay_even_where_todays_rules_would_refuse_them`.
</details>

**A7.** A stocktake finds 3 units while 5 are reserved. What does the lab do?
A) Throws in Apply
B) Refuses the adjustment
C) Cancels two orders automatically
D) Records StockAdjusted(-2) anyway, a fact. OnHand = 3, Reserved = 5, Available = max(0, ...) = 0, and new reservations are refused by the decision method

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 2; test `A_stocktake_may_find_fewer_units_than_are_reserved`.
</details>

**A8.** A receipt was keyed as 10 instead of 1. How is it fixed?
A) Append a NEW event: StockAdjusted(-9, ReceiptCorrection). The wrong receipt stays in the stream, so the history shows the mistake and its correction
B) UPDATE the StockReceived event in mt_events
C) Delete the stream and start over
D) Edit the snapshot

<details><summary>Answer</summary>

**A.** 📖 🎫, 🔍, `StockItem.Adjust`; 🎤 6.
</details>

**A9.** Why do the events carry `string Sku` rather than the `Sku` value object?
A) The value object has no Value property
B) Events are a long-lived storage schema: primitive fields keep stored JSON readable even when value objects (validation, serialization) change later
C) Strings are faster
D) Marten cannot store records

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 2; `StockEvents.cs` comment.
</details>

**A10.** What does the repository do when it loads a SKU?
A) Reads only the snapshot
B) Reads the latest event only
C) Reads the snapshot if it is current, then only the events AFTER its version, and folds them on top; no snapshot and no events → null (SKU not tracked)
D) Reads the whole stream every time

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 3.
</details>

**A11.** When is a snapshot saved?
A) When a stream crosses a multiple of `SnapshotPolicy.Every` (50 by default, 3 in a test), in the same commit as the events
B) Never; Marten does it automatically in this lab
C) Every night by a job
D) After every event

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 3; ⚖️ snapshot.
</details>

**A12.** Why does `StockSnapshot` have a `Shape` and `CurrentShape`?
A) To compress snapshots
B) For JSON formatting
C) To support several SKUs per snapshot
D) When Apply changes, old snapshots no longer mean what the events mean; bumping CurrentShape makes the repository ignore them and replay the stream

<details><summary>Answer</summary>

**D.** 📖 Domain `StockSnapshot`; test `A_snapshot_of_an_older_shape_is_ignored_and_the_whole_stream_replayed`.
</details>

**A13.** What does Marten's `Append(key, expectedVersion, events)` expect as `expectedVersion`, and what does the lab pass?
A) The version the stream must have AFTER the append; the lab passes PersistedVersion + events.Count
B) Always 0
C) The version before the append; the lab passes PersistedVersion
D) The global sequence number

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 4; 🧯 row "the second writer always fails".
</details>

**A14.** Two requests load IP16-PRO-1TB at version 1 (2 units) and both reserve the 2 units. What happens on commit?
A) The first appends; the second gets ConcurrencyConflictException (Wolverine retries on fresh data, where the rule then refuses)
B) PostgreSQL merges them
C) Both succeed and the stock is oversold
D) Both fail

<details><summary>Answer</summary>

**A.** 📖 🔍; tests `Of_two_writers_holding_the_same_version_the_second_is_rejected` and the PostgreSQL version.
</details>

**A15.** How is StockAdjusted v1 (`{ sku, quantity }`, type "stock_adjusted") still read after v2 (`{ sku, delta, reason }`)?
A) The old rows were migrated with SQL
B) System.Text.Json fills in the missing field
C) v2 is written under the new name "stock_adjusted_v2"; an upcaster registered for "stock_adjusted" turns the v1 JSON into a v2 StockAdjusted (delta = quantity, reason = Unspecified) while reading
D) v1 events are skipped

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 4; test `Adjustments_written_last_month_in_the_v1_shape_are_upcast_when_read`.
</details>

**A16.** In Break & Fix 1 (upcaster removed), what happened to the stream OLD-CASE?
A) Nothing; the old adjustment was ignored
B) Its events were upcast anyway
C) It was deleted
D) It could no longer be replayed: reading the v1 event failed, so the item could not be loaded

<details><summary>Answer</summary>

**D.** 📖 💥 1.
</details>

**A17.** Where is Lab 28's inbox kept now, and why there?
A) In Wolverine's envelope table
B) As a Marten document (InventoryInboxRecord) in the SAME session as the events, so "command handled" and its events commit in one transaction
C) In memory only
D) In a separate EF Core table

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 4.
</details>

**A18.** How does `GET /inventory/{sku}/history` compute OnHand after each event?
A) From a separate audit table
B) It reads each snapshot
C) It recomputes with SQL SUM
D) It replays the stream one event at a time with the aggregate's own Apply, so the history and the current stock are the same fold and cannot disagree

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 5.
</details>

## Part B — From the 📚 links

**B1.** According to Martin Fowler, which three capabilities does an event log give you?
A) Encryption, compression, indexing
B) Complete Rebuild, Temporal Query and Event Replay
C) Rollback, commit, savepoint
D) Sharding, caching, replication

<details><summary>Answer</summary>

**B.** 📚 Fowler, Event Sourcing (https://martinfowler.com/eaaDev/EventSourcing.html).
</details>

**B2.** Why does Fowler prefer events expressed as differences ("add $10") rather than absolute values ("set to $110")?
A) They need no timestamp
B) They are smaller
C) Difference events are easy to reverse; with absolute values the event has to store the previous value too
D) They sort better

<details><summary>Answer</summary>

**C.** 📚 Fowler (https://martinfowler.com/eaaDev/EventSourcing.html).
</details>

**B3.** How does Fowler handle calls to external systems during a replay?
A) External systems sit behind a Gateway that is disabled during replay, and query responses are recorded so replays get the same answers
B) Replays are forbidden
C) They are made again
D) They are mocked by the database

<details><summary>Answer</summary>

**A.** 📚 Fowler (https://martinfowler.com/eaaDev/EventSourcing.html).
</details>

**B4.** The Azure Event Sourcing pattern calls the process of rebuilding an entity's current state by replaying its stream...
A) Rehydration
B) Compaction
C) Hydration caching
D) Reconciliation

<details><summary>Answer</summary>

**A.** 📚 Azure, Event Sourcing pattern (https://learn.microsoft.com/en-us/azure/architecture/patterns/event-sourcing).
</details>

**B5.** Which versioning strategy does the Azure page describe as the last resort?
A) Upcasting
B) In-place migration of the stored events
C) Putting the version in the type name
D) Tolerant deserialization

<details><summary>Answer</summary>

**B.** 📚 Azure (https://learn.microsoft.com/en-us/azure/architecture/patterns/event-sourcing).
</details>

**B6.** Why does the Azure page say a message broker such as Kafka is not a substitute for an event store?
A) Brokers are not durable
B) Brokers usually lack per-entity stream queries and optimistic concurrency on a stream
C) Brokers cannot store JSON
D) Brokers are slower

<details><summary>Answer</summary>

**B.** 📚 Azure (https://learn.microsoft.com/en-us/azure/architecture/patterns/event-sourcing).
</details>

**B7.** For personal data in an event store, the Azure page suggests...
A) Encrypting the whole database only
B) Deleting events by hand
C) Never storing customer events
D) Keeping personal data outside the event store, or crypto-shredding with a per-subject key

<details><summary>Answer</summary>

**D.** 📚 Azure (https://learn.microsoft.com/en-us/azure/architecture/patterns/event-sourcing).
</details>

**B8.** What does Marten's `AppendExclusive()` do?
A) Appends to every stream
B) Appends without any check
C) Creates a new stream
D) Takes a database lock on the stream until the session is saved or disposed, serializing writers of that stream

<details><summary>Answer</summary>

**D.** 📚 Marten, Appending Events (https://martendb.io/events/appending.html).
</details>

**B9.** Which API does the Marten documentation recommend for command handlers instead of hand-rolling `Append(streamId, expectedVersion, events)`?
A) AppendOptimistic only
B) FetchForWriting, which returns the current aggregate together with the optimistic concurrency guard
C) AggregateStreamAsync
D) QuickAppend

<details><summary>Answer</summary>

**B.** 📚 Marten (https://martendb.io/events/appending.html).
</details>

**B10.** By default, what event type name does Marten store for a class `OrderStatusChanged`?
A) OrderStatusChanged
B) ORDER_STATUS_CHANGED
C) order_status_changed (snake_case of the class name)
D) orders.order-status-changed

<details><summary>Answer</summary>

**C.** 📚 Marten, Events Versioning (https://martendb.io/events/versioning.html).
</details>

**B11.** What guiding principle opens Marten's Events Versioning page?
A) Always rewrite old events to the newest shape
B) Never rename a class
C) Version every event from day one
D) Do not change past data; compensate for mistakes with new events

<details><summary>Answer</summary>

**D.** 📚 Marten (https://martendb.io/events/versioning.html).
</details>

**B12.** According to Marten's Live Aggregation page, how do you get a stream's state as it was in the past?
A) Restore a database backup
B) It is not possible
C) Query the snapshot table
D) `AggregateStreamAsync<T>(id, version: ...)` or with `timestamp: ...` (time travel)

<details><summary>Answer</summary>

**D.** 📚 Marten, Live Aggregation (https://martendb.io/events/projections/live-aggregates.html).
</details>
