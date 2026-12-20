# Lab 36 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** What did the team do BEFORE writing any code for SF-3601?
A) A design-level Event Storming session with Marketing, Accounting and the PO: events on a timeline, then commands, policies, aggregates and hot spots
B) Split Ordering into microservices
C) Generated tables from the old `Customer` class
D) Picked a rules engine

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 1; `docs/event-storming-loyalty-promotions.md`.
</details>

**A2.** Which two pivotal events drew the boundary between Ordering and Loyalty?
A) Order Paid (Ordering's job ends, Loyalty's begins) and Tier Upgraded (Loyalty decides, Ordering only uses the tier)
B) Customer Registered and Customer Deleted
C) Cart Checked Out and Order Shipped
D) Promotion Drafted and Promotion Ended

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 1; Event Storming §1.
</details>

**A3.** Why did Loyalty become its own bounded context while Promotions stayed inside Ordering?
A) Promotions are less important
B) Marketing asked for it
C) Loyalty has more tables
D) Loyalty has its own expert, language and pace of change and can lag a few seconds behind payment; promotions are needed SYNCHRONOUSLY at checkout, in the same transaction as the order

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 2; ⚖️ "Promotions: own context or inside Ordering?".
</details>

**A4.** What made `Customer` a god aggregate?
A) It had too many methods
B) It used a GUID id
C) Unrelated invariants of several teams (profile, tier, paid orders, loyalty points) in one row: unrelated changes conflicted and every points rule was a PR into Ordering's class
D) It had no repository

<details><summary>Answer</summary>

**C.** 📖 🔍 first section (the god aggregate).
</details>

**A5.** How does `LoyaltyAccount.Earn` stay correct when the broker delivers the same `OrderPaid` twice?
A) RabbitMQ guarantees exactly-once delivery
B) The aggregate keeps a ledger: an order that already has an `Earned` entry earns nothing again — idempotency in the domain, keyed by the order id
C) The handler sleeps before saving
D) A distributed lock

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 3; tests `An_order_earns_once_however_many_times_its_payment_is_delivered`, `A_redelivered_payment_earns_once`.
</details>

**A6.** A member earned points at ×1, then became Gold (×2). Part of that order is refunded. Which multiplier is used to take points back?
A) ×2, today's tier
B) Always ×1
C) ×1, the multiplier stored on the earning entry — she must not lose points she never got
D) The average of both

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 3; test `A_refund_uses_the_multiplier_of_the_earning_not_today_s_tier`.
</details>

**A7.** Which caps apply to a reversal?
A) At most 1,000 points
B) At most what that order earned minus what was already reversed for it, and never below a zero balance
C) None
D) Only the balance

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 3; `LoyaltyAccount.Reverse`.
</details>

**A8.** A 200,000,000 VND order takes a Regular member straight past Silver and Gold. How many `TierUpgraded` events?
A) Three
B) None, tiers change at year end
C) Two, one per tier
D) One — from Regular to the tier the new balance qualifies for

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 3; test `A_big_order_can_skip_a_tier_in_one_upgrade`.
</details>

**A9.** Which Loyalty domain event leaves the context as an integration event?
A) All of them
B) None: Ordering reads Loyalty's table
C) Only `PointsEarned`
D) Only `TierUpgraded`, as `MembershipTierChangedIntegrationEvent` (tier NAMES); `PointsEarned`/`PointsReversed` stay inside so they never become a contract

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 4; `LoyaltyIntegrationEvents`.
</details>

**A10.** What is the relationship between `LoyaltyTier` (Loyalty) and `MembershipTier` (Ordering)?
A) The same class in SharedKernel
B) MembershipTier inherits LoyaltyTier
C) They are unrelated
D) Same names (published language), different models: one answers 'how many points, which multiplier', the other 'which discount, free shipping from where'

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 3; ⚖️ 'Tier: who owns it?'; 🎤 Q8.
</details>

**A11.** Why does Ordering keep a COPY of the tier instead of asking Loyalty at checkout?
A) Loyalty has no API
B) HTTP is not allowed between modules
C) Copies are always more accurate
D) Checkout needs the tier synchronously and must not depend on Loyalty being up; the price of the copy is a few seconds of staleness, which Marketing accepted

<details><summary>Answer</summary>

**D.** 📖 ⚖️ 'Tier: who owns it?'.
</details>

**A12.** How do points leave `Customer` without breaking the running version during deployment?
A) Expand/contract: the property goes, the `LoyaltyPoints` column stays as an EF shadow property, balances are migrated to Loyalty, and a later release drops the column
B) Rename the column
C) Drop the column in the same release
D) Copy the table

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 6.
</details>

**A13.** What does `Promotion.IsRunningAt(now)` check?
A) Only the dates
B) Only that the status is Active
C) Status is Active AND StartsAt ≤ now AND (no EndsAt OR now < EndsAt) — a campaign scheduled for Friday can be activated on Monday and starts by itself
D) That the code is unique

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 5; test `An_active_promotion_runs_inside_its_window_only` (TODO 5).
</details>

**A14.** Why does the promotions API expose `POST /{code}/activate`, `/pause`, `/end` instead of `PUT /{code}` with the whole object?
A) PUT is deprecated
B) Each endpoint is one business decision with its own rule (an ended campaign cannot come back, a window that is over cannot be activated) — task-based, not CRUD
C) It is faster
D) Swagger requires it

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 5, endpoint table.
</details>

**A15.** Why is a segment sent as a NAME (`VipMembers`) and never as a rule?
A) Rules cannot be serialized
B) The segment is a smart enum holding a Specification: rules are code with tests, translatable to SQL for the audience count; a client never sends executable rules
C) EF Core cannot store rules
D) Names are shorter

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 5; ⚖️ "Segment"; test `A_segment_is_a_name_from_the_list_never_a_rule_sent_by_the_client`.
</details>

**A16.** Break & Fix 3 maps every points change to `LoyaltyAccountUpdatedIntegrationEvent { Balance }`. What goes wrong?
A) The outbox fills up
B) Nothing, more events are better
C) A CRUD event: Ordering gets one per order and must re-derive the tier rule from the balance; the balance becomes a contract — test `Reaching_a_tier_publishes_one_fact_for_Ordering` goes red
D) RabbitMQ rejects it

<details><summary>Answer</summary>

**C.** 📖 💥 scenario 3.
</details>

**A17.** With a FANOUT `ordering.events` exchange and a second subscriber queue in the same process, what happened?
A) Messages were lost at the broker
B) Nothing
C) The exchange became a queue
D) Every queue got every Ordering event, so `OrderPlaced` reached Loyalty's queue where the saga's non-sticky handler may run; fixed with a topic exchange and one routing key per event type

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 4, trap 1.
</details>

**A18.** Why did Loyalty 'sometimes' get no points through RabbitMQ, without any error?
A) A 30-second timeout
B) RabbitMQ dropped it
C) The handler threw silently
D) The same envelope id reached two queues of one process; the durable inbox identified messages by id only, so the queue that stored it second dropped it as a duplicate — fixed with `MessageIdentity.IdAndDestination`

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 4, trap 2; 🧯.
</details>

## Part B — From the 📚 links

**B1.** How many steps does the DDD Starter Modelling Process have, and which is the last?
A) 5, ending with Deploy
B) 10, ending with Monitor
C) 3, ending with Design
D) 8, from Understand to Code

<details><summary>Answer</summary>

**D.** 📚 DDD Crew, DDD Starter Modelling Process (https://github.com/ddd-crew/ddd-starter-modelling-process).
</details>

**B2.** Which step does the DDD Starter Modelling Process call the most crucial, one you cannot skip?
A) Strategize
B) Discover
C) Organise
D) Code

<details><summary>Answer</summary>

**B.** 📚 DDD Crew, DDD Starter Modelling Process (https://github.com/ddd-crew/ddd-starter-modelling-process).
</details>

**B3.** How does the DDD Starter Modelling Process describe itself?
A) A replacement for Event Storming
B) A mandatory linear sequence to standardize
C) A guide for beginners, not a linear sequence to standardize as best practice
D) A certification syllabus

<details><summary>Answer</summary>

**C.** 📚 DDD Crew, DDD Starter Modelling Process (https://github.com/ddd-crew/ddd-starter-modelling-process).
</details>

**B4.** On the Aggregate Design Canvas, what do MANY corrective policies suggest?
A) Business logic has been pushed outside the aggregate
B) Too many events
C) High local complexity
D) The aggregate is too small

<details><summary>Answer</summary>

**A.** 📚 DDD Crew, Aggregate Design Canvas (https://github.com/ddd-crew/aggregate-design-canvas).
</details>

**B5.** How does the Aggregate Design Canvas define an aggregate?
A) A graph of objects that is a consistency boundary for domain policies
B) A service with many endpoints
C) A database table with its foreign keys
D) A message handler

<details><summary>Answer</summary>

**A.** 📚 DDD Crew, Aggregate Design Canvas (https://github.com/ddd-crew/aggregate-design-canvas).
</details>

**B6.** According to Fowler, what is the fundamental horror of the Anemic Domain Model?
A) You pay the cost of a domain model (e.g. database mapping) without its benefit: behaviour lives in services, which is procedural design dressed as objects
B) It needs an ORM
C) It uses too much memory
D) It cannot be tested

<details><summary>Answer</summary>

**A.** 📚 Fowler, Anemic Domain Model (https://martinfowler.com/bliki/AnemicDomainModel.html).
</details>

**B7.** What does Fowler (citing Evans) say about the Service Layer in 'Anemic Domain Model'?
A) It replaces the domain model
B) It should hold all business rules
C) It should be removed
D) It should be thin and contain no business rules; it coordinates a behaviourally rich domain model

<details><summary>Answer</summary>

**D.** 📚 Fowler, Anemic Domain Model (https://martinfowler.com/bliki/AnemicDomainModel.html).
</details>

**B8.** Which four patterns does 'What do you mean by Event-Driven?' separate?
A) Pub/sub, queues, topics, streams
B) Saga, outbox, inbox, retry
C) Event Notification, Event-Carried State Transfer, Event Sourcing, CQRS
D) REST, gRPC, GraphQL, SOAP

<details><summary>Answer</summary>

**C.** 📚 Fowler, What do you mean by "Event-Driven"? (https://martinfowler.com/articles/201701-event-driven.html).
</details>

**B9.** Which trap of Event Notification does Fowler name?
A) Synchronous events
B) An event used as a disguised command
C) Events that are too small
D) Events without timestamps

<details><summary>Answer</summary>

**B.** 📚 Fowler, What do you mean by "Event-Driven"? (https://martinfowler.com/articles/201701-event-driven.html).
</details>

**B10.** What is Fowler's conclusion about the Integration Database?
A) Use it only with NoSQL
B) It is fine with views
C) Integration databases should be avoided: the schema becomes a deep point of coupling and must unify what should be separate bounded contexts
D) It is the best way to integrate

<details><summary>Answer</summary>

**C.** 📚 Fowler, Integration Database (https://martinfowler.com/bliki/IntegrationDatabase.html).
</details>

**B11.** What are the three phases of Parallel Change (expand/contract)?
A) Expand, migrate, contract
B) Plan, build, release
C) Branch, merge, tag
D) Copy, switch, delete

<details><summary>Answer</summary>

**A.** 📚 Danilo Sato, Parallel Change (https://martinfowler.com/bliki/ParallelChange.html).
</details>

**B12.** According to Wolverine's sticky handler page, what changed in Wolverine 7.0?
A) Before 7.0 all handlers of one message type were combined into one logical handler by default; from 7.0 each handler type gets its own chain and local queue
B) Sticky handlers were removed
C) Handlers must be static
D) RabbitMQ became mandatory

<details><summary>Answer</summary>

**A.** 📚 Wolverine, Sticky Handler to Endpoint Assignments (https://wolverinefx.net/guide/handlers/sticky.html).
</details>
