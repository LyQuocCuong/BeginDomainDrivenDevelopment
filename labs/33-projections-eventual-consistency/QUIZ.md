# Lab 33 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Why did the Lab 32 way of answering "how much stock is there?" not scale to the warehouse dashboard?
A) The snapshot table was missing
B) Marten cannot store numbers
C) RabbitMQ was too slow
D) It replayed (folded) every stream on every request: the cost grows with the number of EVENTS, and a screen of 2 000 SKUs means 2 000 replays

<details><summary>Answer</summary>

**D.** 📖 🎫 and 🔍 "Events are great for writing, poor for reading".
</details>

**A2.** What is a projection in this lab?
A) A RabbitMQ queue
B) A second source of truth kept by hand
C) A document DERIVED from the events, shaped for one read question; it can be deleted and rebuilt from the events at any time
D) A copy of the aggregate

<details><summary>Answer</summary>

**C.** 📖 🔍 "A projection is not a second copy of the truth"; 🎤 1.
</details>

**A3.** Why is `StockLevelView` registered INLINE?
A) Inline is always faster
B) Ordering asks it "is there stock?" before promising anything: it must never lag, so it is written in the same transaction as the events
C) Marten requires one inline projection
D) Async projections cannot hold numbers

<details><summary>Answer</summary>

**B.** 📖 🎫, 🛠️ step 2, ⚖️ "Inline or async?"; 💥 3.
</details>

**A4.** Why is `StockActivityView` registered ASYNC?
A) Because it has more fields
B) Because it is more important
C) The dashboard can show numbers a moment old (eventual consistency), and the write path should not pay for counting activity
D) Async projections are idempotent automatically

<details><summary>Answer</summary>

**C.** 📖 🎫, 🛠️ step 2, ⚖️.
</details>

**A5.** How do the projections in this lab stay idempotent?
A) They use a lock
B) Marten guarantees exactly-once delivery
C) Each view remembers the last stream version it applied; an event at or below that version is ignored
D) They delete the view before every event

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 1; ⚖️ "Idempotency with what?".
</details>

**A6.** In `ProjectedEvent`, what is the difference between Position and Version?
A) Version is global, Position is per stream
B) Position is the event's place in the WHOLE store (Marten seq_id, across all streams), used for a daemon's progress; Version is its place in its own stream, used for per-view idempotency
C) They are the same
D) Position is a timestamp

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 1.
</details>

**A7.** Why does a projection take its time from `e.RecordedAt` and never from the clock?
A) Marten forbids DateTimeOffset.UtcNow
B) The clock is slow
C) A rebuild next month must produce exactly the same documents; reading the clock would make each rebuild different
D) RecordedAt is shorter

<details><summary>Answer</summary>

**C.** 📖 🔍; 💥 2; test `A_rebuild_gives_exactly_the_views_the_live_projection_built`.
</details>

**A8.** In `InMemoryProjectionDaemon`, what happens if the daemon crashes after writing the views but before saving the checkpoint?
A) The views are deleted
B) The next run starts from the old checkpoint and reads that batch AGAIN (at-least-once); only an idempotent projection counts each event once
C) The events are deleted
D) Nothing is lost and nothing repeats

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 3; test `A_daemon_that_crashes_before_saving_its_checkpoint_still_counts_each_event_once`.
</details>

**A9.** What does a rebuild do?
A) Forgets the views and the checkpoint, then projects every event again from the first one
B) Copies the views to a backup
C) Restarts the API
D) Deletes the events

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 3 and step 5; 🎤 5.
</details>

**A10.** Break & Fix 1 removes the idempotency check. Why do the normal tests still pass?
A) The tests do not use the projection
B) Everything is right as long as each event is read once; numbers only go wrong when a batch is read AGAIN (crash before checkpoint, interrupted rebuild), and then nothing reports an error
C) The check was never used
D) Marten adds the check

<details><summary>Answer</summary>

**B.** 📖 💥 1.
</details>

**A11.** What does `POST /api/v1/inventory/{sku}/adjustments` return in Lab 33, and why?
A) 204 No Content: the adjustment is done
B) 200 OK with the full dashboard
C) 201 Created with the event id
D) 202 Accepted with Location /dashboard?position=N: the event and the inline stock level are committed, but the async dashboard may not include it yet

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 5; test `An_adjustment_is_accepted_and_the_dashboard_shows_it_once_the_projection_caught_up`.
</details>

**A12.** What does `GET /dashboard?position=N` return while the async projection has not reached N?
A) 200 OK with empty rows
B) 202 Accepted with Retry-After: 1 and {status: "processing"}; the client polls again
C) 404 Not Found
D) 500 Internal Server Error

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 5; test `The_dashboard_says_processing_until_the_projection_reaches_the_position_asked_for`.
</details>

**A13.** A job cancels 100 overdue orders while 50 people have the order grid open. Where does the lab stop the flood of reloads?
A) In the domain: a new OrdersBulkCancelled event replaces the 100 OrderCancelled events
B) In the notification layer: the 100 domain events stay, but OrderChangeBroadcaster collects the ids for 500 ms and sends ONE message
C) In the use case: all 100 orders are saved in one transaction
D) In RabbitMQ: a queue holds the messages back until the grids are idle

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 7; ⚖️ "bulk update: where to stop the SignalR spam?"; test `Cancelling_100_overdue_orders_tells_an_open_grid_once`.
</details>

**A14.** A database created in Lab 32 has streams but no StockLevelView. Why, and what does the lab do?
A) An inline projection only sees events written THROUGH it; `PrepareAsync` rebuilds StockLevel once when there are events but no view
B) The upcaster removed them
C) Marten deleted them
D) Nothing; the views appear on the next write

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 6; tests `Prepare_rebuilds_the_inline_view...` and the updated upcast test.
</details>

**A15.** Why does the dashboard read the projection progress BEFORE the views?
A) Marten requires that order
B) Progress is cached
C) So that the data returned is at least as fresh as the progress it reports; reading progress after could claim more than the data shows
D) To save a query

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 4; `GetInventoryDashboardHandler`.
</details>

**A16.** Should `StockItem.Reserve` decide using `StockActivityView` or `StockLevelView` read from the async daemon?
A) No: write decisions use the aggregate loaded from its stream (with an expected version); an async view may lag
B) Only during peaks
C) Only for the flash sale SKU
D) Yes, it is faster

<details><summary>Answer</summary>

**A.** 📖 ⚖️ "Inline or async?"; 🎤 7.
</details>

**A17.** Why should a projection NOT send emails or call external APIs?
A) Marten blocks HTTP
B) Projections cannot use async code
C) A rebuild would run them again for the whole history; side effects belong to subscriptions or handlers with an inbox (Lab 28)
D) Emails are slow

<details><summary>Answer</summary>

**C.** 📖 🎤 9.
</details>

**A18.** Break & Fix 5 replaces the 500 ms window with a debounce ("send once it has been quiet for 500 ms"). What breaks?
A) Nothing: both send the same messages
B) Every order is announced twice
C) While orders keep changing it is never quiet, so NO message is sent: the grids freeze exactly when the shop is busiest
D) The domain events are lost

<details><summary>Answer</summary>

**C.** 📖 💥 scenario 5; 🎤 13; test `Changes_that_never_stop_are_still_announced`.
</details>

## Part B — From the 📚 links

**B1.** Which three projection lifecycles does Marten define?
A) Live, Inline and Async
B) Eager, Lazy, Deferred
C) Sync, Async, Batch
D) Hot, Cold, Solo

<details><summary>Answer</summary>

**A.** 📚 Marten, Projections (https://martendb.io/events/projections/).
</details>

**B2.** According to Marten, what does an Async projection give you?
A) Strong consistency
B) Exactly-once delivery to RabbitMQ
C) Eventual consistency: it runs in a background process after the events are captured
D) Faster event appends because events are batched

<details><summary>Answer</summary>

**C.** 📚 Marten, Projections (https://martendb.io/events/projections/).
</details>

**B3.** What does the Marten projections page say about CQRS and event sourcing?
A) ES requires CQRS
B) Neither requires the other: CQRS does not need event sourcing and event sourcing does not need CQRS
C) They are the same pattern
D) CQRS is deprecated

<details><summary>Answer</summary>

**B.** 📚 Marten, Projections (https://martendb.io/events/projections/).
</details>

**B4.** What does the Marten projections page warn about inline projections in the "Quick" append mode?
A) They cannot be rebuilt
B) They are not persisted
C) IEvent.Version and IEvent.Sequence are not available to them; use the Rich mode, or async/live projections, if you need them
D) They run twice

<details><summary>Answer</summary>

**C.** 📚 Marten, Projections (https://martendb.io/events/projections/).
</details>

**B5.** How is Marten's async daemon run, and is it on by default?
A) As a separate executable that ships with Marten
B) As a PostgreSQL trigger
C) Inside an IHostedService, disabled by default: you call AddAsyncDaemon(DaemonMode.Solo or HotCold)
D) As a Windows service, on by default

<details><summary>Answer</summary>

**C.** 📚 Marten, Async Projections Daemon (https://martendb.io/events/projections/async-daemon.html).
</details>

**B6.** What does DaemonMode.HotCold provide?
A) Two copies of every projection
B) Load distribution across all nodes
C) Leader election with PostgreSQL advisory locks, for FAILOVER (one node runs a shard, another takes over), not for spreading the load
D) A cold backup of the events

<details><summary>Answer</summary>

**C.** 📚 Marten, Async Projections Daemon (https://martendb.io/events/projections/async-daemon.html).
</details>

**B7.** In the daemon's vocabulary, what is the "high water mark"?
A) The newest snapshot version
B) The maximum batch size
C) The largest document
D) The highest event sequence that is safe to process in order (no gaps left by transactions still in flight)

<details><summary>Answer</summary>

**D.** 📚 Marten, Async Projections Daemon (https://martendb.io/events/projections/async-daemon.html).
</details>

**B8.** How do you rebuild a projection in code with Marten?
A) using var daemon = await store.BuildProjectionDaemonAsync(); await daemon.RebuildProjectionAsync(name, token);
B) store.Advanced.ResetAllData()
C) Marten cannot rebuild projections
D) session.Delete<TView>() then wait

<details><summary>Answer</summary>

**A.** 📚 Marten, Rebuilding Projections (https://martendb.io/events/projections/rebuilding.html).
</details>

**B9.** According to Marten's rebuild page, what happens when a rebuild is cancelled halfway?
A) The projection is corrupted for good
B) mt_event_progression stays consistent, and a later RebuildProjectionAsync succeeds because a rebuild resets the projection first
C) The events are rolled back
D) Marten retries forever

<details><summary>Answer</summary>

**B.** 📚 Marten, Rebuilding Projections (https://martendb.io/events/projections/rebuilding.html).
</details>

**B10.** In the Asynchronous Request-Reply pattern, what should the API do with a request that is INVALID?
A) Validate first and answer 400 Bad Request immediately; only a valid request gets 202 Accepted
B) Return 404 Not Found
C) Return 303 See Other
D) Return 202 and fail later

<details><summary>Answer</summary>

**A.** 📚 Azure, Asynchronous Request-Reply (https://learn.microsoft.com/en-us/azure/architecture/patterns/async-request-reply).
</details>

**B11.** Which headers does the pattern recommend on the 202 Accepted response?
A) ETag and Cache-Control
B) Content-Range and Accept-Ranges
C) Location (where to poll) and Retry-After (an estimate of when to check again)
D) Set-Cookie and Vary

<details><summary>Answer</summary>

**C.** 📚 Azure, Asynchronous Request-Reply (https://learn.microsoft.com/en-us/azure/architecture/patterns/async-request-reply).
</details>

**B12.** What does the Azure CQRS page say about read models built from events?
A) They must be updated in the same transaction
B) They are materialized views that act as a durable read-only cache; they can be regenerated by replaying events, may lag (users can see stale data), and their consumer should be idempotent
C) They replace the event store
D) They cannot be denormalized

<details><summary>Answer</summary>

**B.** 📚 Azure, CQRS pattern (https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs).
</details>
