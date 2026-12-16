# Lab 28 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** What is the "dual-write problem" behind ticket SF-2804?
A) One use case writes to two systems (the database and the bus) that share no transaction, so a failure between the two writes leaves them inconsistent
B) Two DbContexts mapping the same table
C) Writing the same row twice in one transaction
D) Two developers editing the same order

<details><summary>Answer</summary>

**A.** 📖 🔍 "two writes, no shared transaction".
</details>

**A2.** In Lab 27, the order was committed and THEN the integration event was published. Which failure did that allow?
A) Deadlocks in PostgreSQL
B) Lost events: a crash between commit and publish, or a subscriber failure swallowed by the bus, and Inventory never hears of the order
C) Ghost events about orders that do not exist
D) Nothing: that order of operations is safe

<details><summary>Answer</summary>

**B.** 📖 🔍 table, rows 1–2; 💥 scenario 2.
</details>

**A3.** What goes wrong if the event is published BEFORE the commit and the commit then fails?
A) The order is saved twice
B) The event is lost
C) Subscribers react to an order that was rolled back — a ghost event (Inventory holds stock for an order that does not exist)
D) The bus retries forever

<details><summary>Answer</summary>

**C.** 📖 🔍 table, row 3; 💥 scenario 1.
</details>

**A4.** How does the Transactional Outbox remove the dual write?
A) The unit of work inserts the integration event into `ordering."OutboxMessages"` in the SAME transaction as the order; a relay publishes the rows later
B) It delays the commit until all subscribers succeeded
C) It wraps the database and the bus in a two-phase commit
D) It publishes the event twice to be safe

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 3.
</details>

**A5.** Why do `OrderPlaced` and `OrderCancelled` carry the order `Lines` in Lab 28?
A) Inventory reads domain events directly
B) EF Core requires it
C) To make the events bigger
D) Because the outbox row is written BEFORE the commit, when the new order cannot be read back from the database; the mapper must build the integration event from the domain event alone

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 1.
</details>

**A6.** What does `OrderingIntegrationEvents.Map` return for `OrderPaid`?
A) The domain event itself
B) It throws
C) An `OrderPaidIntegrationEvent`
D) `null`: no other module needs it, so it never reaches the outbox

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 1, `Ordering_publishes_only_the_domain_events_other_modules_need`.
</details>

**A7.** What does the `Content` column of an outbox row contain?
A) Nothing; only the type is stored
B) The SQL of the order insert
C) The domain event serialized with its value objects
D) The integration event — the PUBLIC contract from `*.Contracts` — as JSON

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 2.
</details>

**A8.** Why does the relay order pending messages by `Sequence` (a bigint identity) instead of `OccurredAt` then `Id`?
A) `OccurredAt` is nullable
B) Identity columns are faster to read
C) Two events of one SaveChanges share the same `OccurredAt`, and Guid v7 is only ordered to the millisecond, so `OrderCancelled` could be sent before `OrderPlaced`; the database-assigned sequence is the real insertion order
D) PostgreSQL cannot sort by timestamps

<details><summary>Answer</summary>

**C.** 📖 🔭 the flaky test found while writing the lab.
</details>

**A9.** Why is the pending-messages index created with `HasFilter("\"ProcessedAt\" IS NULL")`?
A) It is required for jsonb columns
B) It sorts the table on disk
C) It prevents duplicates
D) A partial index contains only the few pending rows, so the relay's query stays cheap even after millions of rows were published

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 2.
</details>

**A10.** The relay publishes a message, then the process dies before `MarkProcessed` is saved. What happens?
A) The message is lost
B) The relay marks it failed
C) The database rolls back the publish
D) The message is published again on the next poll — the outbox gives at-least-once delivery, so consumers must be idempotent

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 4, 🎤 question 3.
</details>

**A11.** Why does `OutboxProcessor` call `store.SaveChangesAsync` after EACH message rather than once per batch?
A) To release the PeriodicTimer
B) To keep the DbContext small
C) EF Core cannot save more than one entity at a time
D) A crash then re-publishes at most one message instead of the whole batch

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 4.
</details>

**A12.** When publishing a message fails, the processor records the failure and STOPS the batch. Why?
A) To save CPU
B) To keep event order: sending a later `OrderCancelled` before the failed `OrderPlaced` would let subscribers see the events out of order
C) To trigger an alert
D) Because the bus is now broken for good

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 4, ⚖️ "stop the batch or skip"; `A_failed_message_holds_back_the_messages_after_it…`.
</details>

**A13.** What happens to a message that has failed `MaxAttempts` (5) times?
A) It is published without its subscribers
B) It is retried forever
C) It is no longer picked up, but stays in the table with `ProcessedAt = null` and its `LastError`, waiting for a human — a minimal dead-letter
D) It is deleted

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 4, `A_message_that_keeps_failing_is_parked_after_the_maximum_attempts`.
</details>

**A14.** How did `InProcessIntegrationEventBus` change in Lab 28?
A) It became asynchronous with a queue
B) It still runs every subscriber in its own scope, but if any failed it throws `IntegrationEventDeliveryException` at the end, so the relay keeps the message and retries it
C) It stops at the first failing subscriber and skips the rest
D) It now stores events in a table

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 5.
</details>

**A15.** `StockItem.Reserve` is already idempotent per order. Which sequence still needs the inbox?
A) Two different orders for the same SKU
B) A stock receipt
C) `OrderPlaced` delivered once
D) `OrderPlaced` → reserve, `OrderCancelled` → release, then `OrderPlaced` delivered AGAIN → without an inbox it reserves stock for a cancelled order

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 6, 💥 scenario 3.
</details>

**A16.** Why is the inbox row committed by `IInventoryUnitOfWork` together with the stock changes, not saved on its own first?
A) Because EF cannot save an inbox alone
B) If the handler fails after a separately-saved inbox row, the event is marked handled but the stock was never changed — and the retry would skip it. One transaction: both or neither
C) The inbox has no primary key
D) To save one round-trip only

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 6, 🧯.
</details>

**A17.** Why is the inbox key `(EventId, Handler)` rather than `EventId` alone?
A) PostgreSQL needs composite keys
B) EventId is not unique
C) One module can have several handlers for the same event; each must handle it exactly once, independently
D) To store the handler's result

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 6.
</details>

**A18.** Two deliveries of the same event race each other and both pass `TryStartAsync`. What happens?
A) Stock is reserved twice
B) Both commits succeed
C) The second commit violates the inbox primary key and rolls back; the bus throws, the relay retries, and the retry finds the inbox row — the event is still handled once
D) The relay deletes the message

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 6.
</details>

## Part B — From the 📚 links

**B1.** According to Chris Richardson's *Transactional outbox* pattern, what is the problem being solved?
A) How to scale a message broker
B) How to version message contracts
C) How to query data owned by several services
D) How to atomically update the database and send messages to a message broker

<details><summary>Answer</summary>

**D.** 📖 [Pattern: Transactional outbox](https://microservices.io/patterns/data/transactional-outbox.html).
</details>

**B2.** Why does the *Transactional outbox* page rule out two-phase commit?
A) The database and/or the broker may not support 2PC, and coupling the service to both is undesirable
B) 2PC is too slow for small messages
C) 2PC requires event sourcing
D) 2PC loses messages

<details><summary>Answer</summary>

**A.** 📖 [Pattern: Transactional outbox](https://microservices.io/patterns/data/transactional-outbox.html), Forces.
</details>

**B3.** Which two message-relay implementations does the *Transactional outbox* page name as related patterns?
A) Saga and CQRS
B) Circuit breaker and Retry
C) Polling publisher and Transaction log tailing
D) Competing consumers and Fan-out

<details><summary>Answer</summary>

**C.** 📖 [Pattern: Transactional outbox](https://microservices.io/patterns/data/transactional-outbox.html).
</details>

**B4.** Per the *Transactional outbox* page, why might the relay publish a message more than once, and what follows?
A) Because two services share a table; use 2PC
B) It never does: the pattern guarantees exactly-once
C) Because the broker duplicates messages randomly; nothing can be done
D) It may crash after publishing but before recording that it did; consumers must therefore be idempotent, e.g. by tracking processed message IDs

<details><summary>Answer</summary>

**D.** 📖 [Pattern: Transactional outbox](https://microservices.io/patterns/data/transactional-outbox.html), Issues.
</details>

**B5.** In the *Idempotent Consumer* pattern, how does the consumer detect a duplicate?
A) By comparing message payloads byte by byte
B) It records the IDs of processed messages in the database and checks them when a message arrives
C) By the message timestamp
D) It asks the broker whether the message was delivered before

<details><summary>Answer</summary>

**B.** 📖 [Pattern: Idempotent Consumer](https://microservices.io/patterns/communication-style/idempotent-consumer.html).
</details>

**B6.** With a separate `PROCESSED_MESSAGES` table, what is its primary key, and when is a row inserted?
A) An auto-increment id, before the transaction starts
B) `subscriberId`, once per subscriber
C) `(subscriberId, messageID)`, inserted inside the handler's transaction — a duplicate makes the INSERT fail and the handler rolls back and ignores the message
D) `messageID`, after committing the business changes

<details><summary>Answer</summary>

**C.** 📖 [Pattern: Idempotent Consumer](https://microservices.io/patterns/communication-style/idempotent-consumer.html).
</details>

**B7.** In Kamil Grzybek's *The Outbox Pattern*, where are domain events added to the outbox?
A) In the unit of work's commit, serialized and added to the outbox before `SaveChangesAsync`, so they are saved in the same transaction as the business data
B) In a domain-event handler after the commit
C) In the controller
D) In the message broker

<details><summary>Answer</summary>

**A.** 📖 [The Outbox Pattern](https://www.kamilgrzybek.com/blog/posts/the-outbox-pattern).
</details>

**B8.** What does Grzybek call the delivery guarantee of his outbox processing, and what does it require?
A) Exactly-once; nothing
B) "Once-Or-More" (at-least-once): a failure between publishing and marking the row re-sends the message, so receivers should be idempotent
C) At-most-once; a retry policy
D) Best-effort; a dead-letter queue

<details><summary>Answer</summary>

**B.** 📖 [The Outbox Pattern](https://www.kamilgrzybek.com/blog/posts/the-outbox-pattern).
</details>

**B9.** In Milan Jovanović's *Implementing the Outbox Pattern*, what must `AddToOutbox` reuse so the two writes are atomic?
A) The same HTTP request
B) The same background job
C) The same message broker channel
D) The order's database connection and transaction — a separate connection makes the two writes non-atomic

<details><summary>Answer</summary>

**D.** 📖 [Implementing the Outbox Pattern](https://www.milanjovanovic.tech/blog/implementing-the-outbox-pattern).
</details>

**B10.** According to Milan's article, how should several outbox workers avoid processing the same rows?
A) Use a bigger polling interval
B) Give each worker its own outbox table
C) Delete rows before publishing
D) `SELECT … FOR UPDATE SKIP LOCKED`, so rows locked by one worker's transaction are skipped by the others

<details><summary>Answer</summary>

**D.** 📖 [Implementing the Outbox Pattern](https://www.milanjovanovic.tech/blog/implementing-the-outbox-pattern).
</details>

**B11.** Which options for atomic publishing does Microsoft's *Subscribing to events* page list?
A) Full Event Sourcing, transaction log mining, and the Outbox pattern (a transactional table for integration events)
B) Retry policies and circuit breakers
C) Distributed transactions (MSDTC) only
D) GraphQL subscriptions

<details><summary>Answer</summary>

**A.** 📖 [Subscribing to events — .NET Microservices](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events).
</details>

**B12.** Which example does Microsoft's *Subscribing to events* page give of an idempotent versus a non-idempotent operation?
A) "Create an order" versus "delete an order"
B) "Set the price to $25" is idempotent; "add $5 to the price" is not
C) "Send an e-mail" versus "log a line"
D) "Read the price" versus "write the price"

<details><summary>Answer</summary>

**B.** 📖 [Subscribing to events — .NET Microservices](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events).
</details>
