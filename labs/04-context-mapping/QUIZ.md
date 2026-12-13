# Lab 04 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** In a context map, what does "upstream" mean?
A) The side that sends data
B) The side whose changes affect the other side
C) The side with more developers
D) The side running on the bigger server

<details><summary>Answer</summary>

**B.** The direction of influence, not necessarily the direction of the data. 📖 🔍 *Upstream / Downstream*; 🧯.
</details>

**A2.** What caused part (1) of SF-1005 (nobody could place an order)?
A) Inventory's database was full
B) The payment gateway was down
C) Ordering was hit by a DDoS attack
D) Ordering read Inventory's internal `StockItem` model directly; Inventory renamed a field, so Ordering computed the stock
wrongly

<details><summary>Answer</summary>

**D.** A hidden dependency on the upstream's internal model. 📖 🎫; 💥 scenario A.
</details>

**A3.** Which pattern describes "the upstream opens one common protocol for all downstreams"?
A) Open Host Service
B) Conformist
C) Separate Ways
D) Shared Kernel

<details><summary>Answer</summary>

**A.** In ShopFlow: Inventory's `IStockAvailability`. 📖 🔍 the *9 patterns* table.
</details>

**A4.** `StockAvailabilityV1` is an example of which pattern?
A) Big Ball of Mud
B) Anticorruption Layer
C) Published Language
D) Partnership

<details><summary>Answer</summary>

**C.** A documented, versioned exchange language, usually paired with OHS. 📖 🔍 the *9 patterns* table; 🎤 question 3.
</details>

**A5.** Which two parts make up the Anticorruption Layer in the solution?
A) Adapter (calls the SDK, implements Ordering's port) and Translator (translates codes and money units)
B) Controller and Repository
C) Database and cache
D) Command and Query

<details><summary>Answer</summary>

**A.** `PayGateAdapter` + `PayGateTranslator`. 📖 🔍 *(2) PayGate → Ordering*.
</details>

**A6.** What should **not** go into an ACL?
A) Mapping the vendor's error codes
B) Converting money units ×100
C) Business rules and process orchestration
D) Calling the vendor's SDK

<details><summary>Answer</summary>

**C.** An ACL only translates; decisions are made in `CheckoutService` / the domain. 📖 🔍 end of section (2); 🧯.
</details>

**A7.** Why was Ordering ↔ Pricing chosen as a **Partnership**?
A) Pricing is a generic subdomain
B) The two teams have nothing to do with each other
C) Pricing is an external system
D) Two core domains depend on each other and must be planned and delivered together

<details><summary>Answer</summary>

**D.** A "mutually dependent" team relationship. 📖 `context-map.md`; 🔍 the team relationships table.
</details>

**A8.** Why was the identity provider chosen as **Conformist** rather than an ACL?
A) Identity is a core domain
B) The standard OIDC model is good enough; translating it is not worth the cost
C) The identity provider cannot be called
D) Identity has no model

<details><summary>Answer</summary>

**B.** 📖 the relationships table in `context-map.md`; 🎤 question 4.
</details>

**A9.** What does the test `Stock_availability_v1_keeps_its_wire_format` protect?
A) The JSON format of the V1 contract that Ordering depends on
B) Inventory's performance
C) The database connection
D) The payment gateway's error codes

<details><summary>Answer</summary>

**A.** A consumer-side contract test: renaming a V1 field turns it red at once. 📖 🛠️ *Step 4*; 💥 scenario B.
</details>

**A10.** In the solution, when the Inventory team renames `QtyOnHand` to `OnHandQuantity`, what has to change?
A) Ordering and every downstream
B) The Contracts project
C) Nothing
D) Only the mapping in `InventoryOpenHostService`

<details><summary>Answer</summary>

**D.** The internal model changes freely behind the Open Host Service. 📖 💥 scenario B.
</details>

**A11.** How does the ACL handle code `42`, which is not in the vendor's documentation?
A) Throws an exception that crashes the order flow
B) Translates it to `PaymentOutcome.Failed` — the safe choice
C) Treats it as a successful payment
D) Ignores it and returns `null`

<details><summary>Answer</summary>

**B.** The ACL is where you decide how to handle surprises from outside. 📖 🔭; `PayGateTranslatorTests`.
</details>

**A12.** How is the Catalog ↔ Loyalty relationship marked?
A) Shared Kernel
B) Customer–Supplier
C) Separate Ways — no integration, each side does its own thing
D) Conformist

<details><summary>Answer</summary>

**C.** The integration cost outweighs the benefit. 📖 `context-map.md`.
</details>

**A13.** How does `ShopFlow.Legacy` (Lab 00) appear on the map?
A) Partnership with Ordering
B) Shared Kernel with every context
C) Big Ball of Mud, wrapped in an ACL so the "mud" does not spread into the new model
D) It does not appear

<details><summary>Answer</summary>

**C.** It will be "strangled" gradually in Lab 34. 📖 `context-map.md`; 🔍 the *9 patterns* table.
</details>

**A14.** Which convention is right for the Inventory team when a big contract change is needed?
A) Keep V1, add V2 alongside it, and warn the downstreams in advance
B) Change V1 directly; downstreams fix themselves
C) Delete V1 as soon as V2 exists
D) Never change anything

<details><summary>Answer</summary>

**A.** 📖 `context-map.md` *Decision for SF-1005*; 🎤 question 5.
</details>

**A15.** What does the test `Only_the_anti_corruption_layer_knows_the_payment_vendor` check?
A) Every class in Ordering uses `PayGate.Sdk`
B) The vendor SDK has no bugs
C) Ordering does not reference Inventory
D) Outside the `ShopFlow.Ordering.AntiCorruption` namespace, no Ordering type depends on `PayGate.Sdk`

<details><summary>Answer</summary>

**D.** 📖 `ContextMapTests`; 💥 scenario C.
</details>

**A16.** Where are the contexts wired together?
A) Inside Ordering
B) Outside the contexts — in the tests, and later in the API host (composition root)
C) In the Contracts project
D) In the ACL

<details><summary>Answer</summary>

**B.** `CheckoutTests` creates `InventoryOpenHostService` and `PayGateAdapter` itself and passes them to
`CheckoutService`. 📖 🛠️ *Step 4*.
</details>

**A17.** What does ShopFlow's Shared Kernel contain?
A) Only `Sku`
B) The whole `Product`
C) `Order` and `OrderLine`
D) The whole Contracts project

<details><summary>Answer</summary>

**A.** Changing `Sku` needs all 4 teams to agree — which is why it is kept tiny. 📖 `context-map.md`; 🧯 last row.
</details>

**A18.** Why does start report a customer who "cancelled on purpose" as "payment failed"?
A) The payment gateway returned the wrong code
B) The customer entered a wrong card
C) Ordering only understands code `"00"`; every other code (including `24` = customer cancelled) becomes a failure
D) The network was slow

<details><summary>Answer</summary>

**C.** Ordering speaks the vendor's language without translating. 📖 🎫 part (2); start's `CheckoutService`.
</details>

## Part B — From the 📚 links

**B1.** According to the DDD Crew Context Mapping README, how many context map patterns and how many team relationship types
are there?
A) 9 patterns and 3 team relationships
B) 5 patterns and 2 team relationships
C) 12 patterns and 4 team relationships
D) 3 patterns and 9 team relationships

<details><summary>Answer</summary>

**A.** 📖 [Context Mapping](https://github.com/ddd-crew/context-mapping) — introduction.
</details>

**B2.** According to DDD Crew, what does a "Mutually Dependent" relationship mean?
A) The two systems are unrelated
B) One side decides everything
C) The two systems must be delivered together and need close communication
D) The two systems share a database

<details><summary>Answer</summary>

**C.** 📖 [Context Mapping](https://github.com/ddd-crew/context-mapping) — *Team Relationships*.
</details>

**B3.** According to DDD Crew, what does a "Free" relationship mean?
A) Using free software
B) No documentation needed
C) The upstream does not charge the downstream
D) Changes in other contexts do not affect the success or failure of this context

<details><summary>Answer</summary>

**D.** 📖 [Context Mapping](https://github.com/ddd-crew/context-mapping) — *Team Relationships*.
</details>

**B4.** What does DDD Crew say the "Big Ball of Mud" pattern on a context map is for?
A) An architecture to aim for
B) Marking an area with a poor-quality model, whose mess should not spread to other contexts
C) A quick way to integrate
D) A kind of Shared Kernel

<details><summary>Answer</summary>

**B.** 📖 [Context Mapping](https://github.com/ddd-crew/context-mapping) — *Context Map Patterns*.
</details>

**B5.** According to DDD Crew, which pattern is Published Language usually combined with?
A) Separate Ways
B) Open-host Service
C) Big Ball of Mud
D) Conformist

<details><summary>Answer</summary>

**B.** 📖 [Context Mapping](https://github.com/ddd-crew/context-mapping) — *Context Map Patterns*.
</details>

**B6.** According to Microsoft (*Anti-corruption Layer pattern*), who first described this pattern?
A) Martin Fowler in *Refactoring*
B) The Gang of Four
C) Microsoft in eShop
D) Eric Evans in the Domain-Driven Design book

<details><summary>Answer</summary>

**D.** 📖 [Anti-corruption Layer pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer) — introduction.
</details>

**B7.** According to Microsoft, how can an ACL be implemented?
A) As a component inside the application or as an independent service, acting as a facade/adapter that translates between
systems
B) Only as a stored procedure
C) Only in the frontend
D) Only with a message queue

<details><summary>Answer</summary>

**A.** 📖 [Anti-corruption Layer pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer) — *Solution*.
</details>

**B8.** According to Microsoft, what should you consider when using an ACL?
A) An ACL reduces latency
B) An ACL must always exist forever
C) An ACL adds latency and one more service to manage/scale; it may be kept long term or retired after the migration
D) An ACL needs no input validation

<details><summary>Answer</summary>

**C.** The article also advises validating incoming data at the boundary because trust levels differ. 📖 [ACL pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer) — *Problems and considerations*.
</details>

**B9.** According to Microsoft, when should you **not** use an ACL?
A) When integrating a legacy system
B) During a multi-stage migration
C) When the two systems have different semantics
D) When there is no significant semantic difference between the two systems

<details><summary>Answer</summary>

**D.** 📖 [ACL pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer) — *When to use this pattern*.
</details>

**B10.** How does the Vaadin article describe the **Conformist** pattern?
A) The downstream team accepts the upstream's model because the upstream has no incentive to accommodate them
B) Two teams co-own part of the model
C) The upstream must prioritise the downstream's needs
D) The downstream rewrites the services it needs

<details><summary>Answer</summary>

**A.** 📖 [DDD Part 1: Strategic DDD](https://vaadin.com/blog/ddd-part-1-strategic-domain-driven-design) — *Context Maps and Integration Patterns*.
</details>

**B11.** According to the Vaadin article, how should an Open Host Service's protocol be kept?
A) Changed often to suit each downstream
B) The more options the better
C) Simple and stable; special cases get their own integration points
D) Secret, usable by only one downstream

<details><summary>Answer</summary>

**C.** 📖 [Vaadin](https://vaadin.com/blog/ddd-part-1-strategic-domain-driven-design) — *Context Maps and Integration Patterns › Open Host Service*.
</details>

**B12.** According to the Vaadin article, if a lot of model code ends up in the Shared Kernel, what does that signal?
A) The Shared Kernel is working well
B) Perhaps the two contexts should be merged
C) It is time to move to microservices
D) The Ubiquitous Language should be dropped

<details><summary>Answer</summary>

**B.** 📖 [Vaadin](https://vaadin.com/blog/ddd-part-1-strategic-domain-driven-design) — *Context Maps and Integration Patterns › Shared Kernel*.
</details>
