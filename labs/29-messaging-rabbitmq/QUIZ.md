# Lab 29 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Lab 28 already had a transactional outbox. What was fundamentally missing that Lab 29 adds?
A) Domain events
B) An inbox table
C) A message broker that holds messages independently of the sending and receiving processes, so other services can subscribe by binding their own queue
D) A database transaction

<details><summary>Answer</summary>

**C.** 📖 🔍 "Lab 28 is right, but home-made".
</details>

**A2.** Ordering now publishes to RabbitMQ. Why is an outbox STILL needed?
A) To keep messages in order
B) Sending to the broker is a write outside the database: commit-then-send can lose the message, send-then-commit can create a ghost event
C) Wolverine requires it to start
D) RabbitMQ cannot store messages

<details><summary>Answer</summary>

**B.** 📖 🔍 "With a broker, there is still a dual write at the edge"; 🎤 1.
</details>

**A3.** Why does the lab pin WolverineFx 6.68.4 instead of the newest 7.1.1?
A) 7.x does not support RabbitMQ
B) 7.x is not MIT-licensed
C) WolverineFx.Postgresql 7.x pulls Weasel 10 → Npgsql 11 → Microsoft.Extensions 11, which clashes (NU1605) with the repo's .NET 10 / EF Core 10 / Npgsql 10 stack
D) 6.68.4 is faster

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 1: choose versions by the whole dependency tree.
</details>

**A4.** Why does `UseShopFlowMessaging` call `opts.Discovery.DisableConventionalDiscovery()`?
A) Conventional discovery does not work with RabbitMQ
B) By convention Wolverine treats public classes named `…Handler` as message handlers; Ordering's mediator handlers (`CheckoutCartHandler`…) must not become message handlers by accident, so modules include theirs explicitly
C) It is required for the durable inbox
D) To speed up start-up only

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 2.
</details>

**A5.** The first run of the module tests threw `InvalidServiceLocationException`. Why, and what did the lab do?
A) The handlers were not public; make them public
B) RabbitMQ was not running; start Docker
C) The DbContext was scoped; make it singleton
D) Wolverine 6 forbids service location in generated code by default; our adapters are internal or registered with lambdas, so the lab sets `ServiceLocationPolicy.AlwaysAllowed` (with a comment)

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 2, 🧯.
</details>

**A6.** Without a RabbitMQ connection string, how do Ordering's events reach Inventory's handlers?
A) They are dropped
B) Through the Lab 28 relay
C) Wolverine routes them through local in-process queues to the same handlers, with the same retry policies — this is how the fast tests run without Docker
D) Through PostgreSQL LISTEN/NOTIFY

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 2, step 7.
</details>

**A7.** In `EfUnitOfWork`, what does `outbox.SaveChangesAndFlushMessagesAsync(...)` do?
A) Only flushes messages; the DbContext must be saved separately
B) Sends the messages, then commits
C) Opens a distributed transaction with RabbitMQ
D) Commits the aggregates AND the stored envelopes in one transaction, then hands the envelopes to the sender

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 3.
</details>

**A8.** Why does the lab pass `MultiFlushMode.AllowMultiples`?
A) To send each message twice
B) To enable batching in RabbitMQ
C) It is required with PostgreSQL
D) The default `OnlyOnce` ignores a second flush on the same scoped outbox; a domain-event handler may call `SaveChangesAsync` again in the same request (nested unit of work)

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 3.
</details>

**A9.** What does the migration `RetireHandWrittenOutbox` do, and what is the deployment caveat?
A) It creates Wolverine's tables; none
B) It adds an index; run it twice
C) It renames the table to wolverine_outgoing_envelopes; none
D) It drops `ordering."OutboxMessages"`; deploy only after the old relay has drained the rows still pending, otherwise those events are lost

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 3.
</details>

**A10.** Who creates the `wolverine` schema tables (outgoing/incoming envelopes, dead letters)?
A) The RabbitMQ management plugin
B) An EF Core migration of OrderingDbContext
C) Wolverine itself at start-up (through Weasel), not EF migrations
D) A SQL script in docker-compose

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 3; `Wolverine_keeps_its_envelopes_in_its_own_schema_of_the_same_database`.
</details>

**A11.** Ordering publishes to the `ordering.events` exchange. Where is the queue `inventory.ordering-events` declared and bound?
A) In docker-compose.yml
B) In Ordering, which lists all its subscribers
C) In Inventory (`InventoryMessaging`): Inventory owns its queue and binds it to Ordering's exchange; Ordering does not know who listens
D) Nowhere: RabbitMQ creates it automatically on publish

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 3–4.
</details>

**A12.** How do Inventory's `IIntegrationEventHandler<T>` classes become Wolverine handlers without referencing Wolverine?
A) They inherit from a Wolverine base class
B) They carry a `[WolverineHandler]` attribute
C) Inventory.Infrastructure calls `IncludeIntegrationEventHandlersFrom(assembly)`, which calls `opts.Discovery.IncludeType(t)` for each implementation; Wolverine generates code that creates the class in a scope and calls `HandleAsync`
D) They are registered as `IHostedService`

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 4; architecture test `Only_infrastructure_knows_the_message_broker`.
</details>

**A13.** Why does Inventory keep its own inbox (`EventId`) although Wolverine has a durable inbox?
A) Wolverine's inbox recognises the same ENVELOPE; a manual replay or a re-publish of the same event is a new envelope with the same EventId, and our handler commits before Wolverine marks the envelope handled
B) Wolverine's inbox only works with SQL Server
C) To make the handler faster
D) Because the inbox is required by RabbitMQ

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 4, 🎤 2, 💥 1.
</details>

**A14.** Why does the Inventory listener use `ListenerCount(1)`?
A) To make the dead-letter queue work
B) Two reservations of the same SKU in parallel would only fight over its version (optimistic concurrency) and retry
C) RabbitMQ allows only one consumer per queue
D) It disables the inbox

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 4.
</details>

**A15.** Ordering v2 REMOVES the `items` field from `OrderPlacedIntegrationEvent`. What does an Inventory still on v1 observe?
A) A deserialization exception, so the message goes to the dead-letter queue
B) Wolverine converts it automatically
C) The broker rejects the message
D) No error at all: `Items` is silently null — which is why fields are never removed or renamed

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 6; `A_field_removed_by_a_newer_Ordering_silently_becomes_null_in_an_older_Inventory`.
</details>

**A16.** Why is moving `OrderPlacedIntegrationEvent` to another namespace a breaking change?
A) EF Core maps it by namespace
B) The message type name on the wire is the full .NET type name; old consumers have no handler for the new name
C) RabbitMQ routes by namespace
D) JSON cannot serialize namespaces

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 6; `Consumers_find_the_handler_by_the_full_type_name…`.
</details>

**A17.** 💥 Scenario 3 removes the retry policies. What happens to a single version conflict in Inventory?
A) It is retried forever
B) The order is cancelled
C) Nothing: Wolverine retries 3 times by default
D) Wolverine moves the message to the dead-letter queue after ONE failed attempt, so the stock is never reserved

<details><summary>Answer</summary>

**D.** 📖 💥 scenario 3.
</details>

**A18.** How do the fast module tests wait for Inventory to react, without sleeping or polling?
A) By calling the relay manually
B) `Thread.Sleep(2000)`
C) A Wolverine tracked session: `TrackActivity(...).ExecuteAndWaitAsync(...)` waits until every message caused by the action (and its retries or dead-lettering) is finished
D) By reading the RabbitMQ management API

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 7; `ModularMonolith.TrackAsync`.
</details>

## Part B — From the 📚 links

**B1.** According to Wolverine's *Durable Messaging* page, how does Wolverine avoid inconsistency between the database and the broker?
A) It does not use 2PC; the transactional outbox keeps outgoing messages in the application database and a relay sends them
B) It uses two-phase commit
C) It disables broker persistence
D) It sends synchronously and waits for an ack before committing

<details><summary>Answer</summary>

**A.** 📖 [Durable Messaging — Wolverine](https://wolverinefx.net/guide/durability/).
</details>

**B2.** What does the *Durable Messaging* page say happens to messages still pending when a node goes down?
A) They are reloaded from storage and processed after restart by the DurabilityAgent hosted service
B) RabbitMQ resends them
C) They are lost
D) They are moved to the dead-letter queue

<details><summary>Answer</summary>

**A.** 📖 [Durable Messaging — Wolverine](https://wolverinefx.net/guide/durability/).
</details>

**B3.** Which delivery guarantee does the Wolverine outbox give, according to its docs?
A) At-least-once: retries and crash recovery can send or process a message again
B) Exactly-once
C) At-most-once
D) Best-effort only

<details><summary>Answer</summary>

**A.** 📖 [Durable Messaging — Wolverine](https://wolverinefx.net/guide/durability/).
</details>

**B4.** What does `modelBuilder.MapWolverineEnvelopeStorage()` add, according to the EF Core outbox page?
A) A second DbContext
B) The envelope tables to the DbContext model, so EF Core can batch the envelope writes with the entity changes
C) A migration for RabbitMQ
D) Automatic retries

<details><summary>Answer</summary>

**B.** 📖 [Transactional Inbox and Outbox with EF Core](https://wolverinefx.net/guide/durability/efcore/outbox-and-inbox.html).
</details>

**B5.** With the non-generic `IDbContextOutbox`, what must you call before publishing?
A) `Enroll(dbContext)`
B) `BeginTransaction()`
C) `UseDurableOutbox()`
D) `FlushOutgoingMessagesAsync()`

<details><summary>Answer</summary>

**A.** 📖 [Transactional Inbox and Outbox with EF Core](https://wolverinefx.net/guide/durability/efcore/outbox-and-inbox.html).
</details>

**B6.** By default, how many connections does Wolverine's RabbitMQ transport open per broker?
A) Two: one for listening and one for sending, shared by all endpoints
B) One per message handler
C) One shared for everything
D) One per queue

<details><summary>Answer</summary>

**A.** 📖 [Using Rabbit MQ — Wolverine](https://wolverinefx.net/guide/messaging/transports/rabbitmq/).
</details>

**B7.** Per Wolverine's *Error Handling* page, what happens by default when a message exhausts its retries?
A) It is moved to the error (dead-letter) queue; discarding must be configured explicitly
B) It is retried forever
C) The listener stops
D) It is discarded

<details><summary>Answer</summary>

**A.** 📖 [Error Handling — Wolverine](https://wolverinefx.net/guide/handlers/error-handling.html).
</details>

**B8.** What does Wolverine's *Test Automation Support* page say a tracked session includes?
A) Only messages to external transports
B) Only failed messages
C) Every message ever received by the host
D) Only messages sent, published or scheduled during the session

<details><summary>Answer</summary>

**D.** 📖 [Test Automation Support — Wolverine](https://wolverinefx.net/guide/testing.html).
</details>

**B9.** In the AMQP 0-9-1 model, what does a FANOUT exchange do with the routing key?
A) Matches it against patterns with * and #
B) Uses it as the queue name
C) Matches it exactly
D) Ignores it and copies each message to every bound queue

<details><summary>Answer</summary>

**D.** 📖 [AMQP 0-9-1 Model Explained — RabbitMQ](https://www.rabbitmq.com/tutorials/amqp-concepts).
</details>

**B10.** According to the AMQP concepts page, why must consumers be idempotent when using manual acknowledgements?
A) Because unacknowledged messages are redelivered when a consumer dies
B) Because queues are not durable
C) Because exchanges duplicate messages
D) Because acks are optional

<details><summary>Answer</summary>

**A.** 📖 [AMQP 0-9-1 Model Explained — RabbitMQ](https://www.rabbitmq.com/tutorials/amqp-concepts).
</details>

**B11.** How does RabbitMQ's *Consumer Acknowledgements and Publisher Confirms* page describe automatic acknowledgement mode?
A) Identical to publisher confirms
B) The safest mode
C) "Fire-and-forget" and unsafe: messages can be lost if the connection or channel closes before the consumer processed them
D) Required for quorum queues

<details><summary>Answer</summary>

**C.** 📖 [Consumer Acknowledgements and Publisher Confirms — RabbitMQ](https://www.rabbitmq.com/docs/confirms).
</details>

**B12.** According to RabbitMQ's *Dead Letter Exchanges* page, which of these dead-letters a message?
A) The queue as a whole expiring
B) Being published to a fanout exchange
C) Being acknowledged by a consumer
D) Being rejected with requeue=false, per-message TTL expiry, exceeding the queue length limit, or exceeding a quorum queue's delivery limit

<details><summary>Answer</summary>

**D.** 📖 [Dead Letter Exchanges — RabbitMQ](https://www.rabbitmq.com/docs/dlx).
</details>
