# Lab 03 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** What was the root cause of SF-1004 (the TV's price rising by 50,000 VND on its own)?
A) Marketing entered the wrong price
B) The payment gateway added a fee
C) A rounding bug in the database
D) Pricing and Shipping shared the `WeightKg` property of one `Product` class; Shipping changed its meaning

<details><summary>Answer</summary>

**D.** One model for several contexts → one team's change breaks another team. 📖 🎫; 🔍 *"Product" is four concepts*.
</details>

**A2.** Where does a subdomain belong?
A) Solution space — how the code is split
B) Problem space — how the business divides its areas
C) The Infrastructure layer
D) The database schema

<details><summary>Answer</summary>

**B.** It is the Bounded Context that belongs to the solution space. 📖 🔍 the *Problem space vs Solution space* table.
</details>

**A3.** What is a Bounded Context?
A) A boundary inside which one model and one language are consistent, and each term has exactly one meaning
B) A database table
C) A layer of Clean Architecture
D) A mandatory microservice

<details><summary>Answer</summary>

**A.** It can be a namespace, a module or a service — what matters is the model/language boundary. 📖 🔍 *Bounded Context*;
🎤 question 5.
</details>

**A4.** Which ShopFlow subdomains are classified as **Core**?
A) Payment and Identity
B) Catalog and Shipping
C) Pricing & Promotions and Ordering
D) Inventory and Loyalty

<details><summary>Answer</summary>

**C.** Where ShopFlow competes (promotions, COD, returns). 📖 `solution/docs/subdomains.md`.
</details>

**A5.** What is a sensible strategy for a **generic** subdomain such as Payment?
A) Give it to the best team and build it with full DDD
B) Ignore it completely
C) Buy/rent an existing solution and isolate it behind an Anti-Corruption Layer
D) Merge it into Ordering

<details><summary>Answer</summary>

**C.** Generic = everyone needs it, and it is the same in every company. 📖 🔍 the *Core / Supporting / Generic* table; 🎤
question 2.
</details>

**A6.** In the solution, what **may** the contexts share?
A) Only the SKU identifier (a very small Shared Kernel)
B) The whole `Product` class
C) One shared `DbContext`
D) Nothing at all, not even the SKU

<details><summary>Answer</summary>

**A.** `ShopFlow.SharedKernel.Sku`; each context keeps its own data and they match up through the SKU. 📖 🛠️ *Step 2*.
</details>

**A7.** The product page needs the name, the price and whether it is in stock. How does the solution handle it?
A) Catalog calls Pricing and Inventory directly
B) Add price and stock to `Catalog.Product`
C) Recreate a shared `Product` class
D) Compose the data in `Storefront.ProductPage`, outside the contexts

<details><summary>Answer</summary>

**D.** Composing outside the contexts keeps them independent. 📖 🛠️ *Step 2*, point 3; 🧯.
</details>

**A8.** In the solution, who decides the bulky-item surcharge?
A) The Shipping team, based on the box weight
B) Marketing, set explicitly through `PriceListEntry.ChargeBulkySurcharge`
C) The warehouse, based on the shelf location
D) It is computed automatically from the dimensions

<details><summary>Answer</summary>

**B.** A rule belongs to its owner (Pricing), not inferred from another context's data. 📖 🔍 the ✅ code example; test
`Marketing_decides_the_bulky_surcharge_explicitly`.
</details>

**A9.** What does the test `A_context_does_not_depend_on_another_context` use to check?
A) Reads `.cs` files with a regex
B) NetArchTest reads the assemblies' IL to see which types depend on which
C) Runs the app and calls HTTP
D) Counts lines of code

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 3*.
</details>

**A10.** Which heuristic is **not** on the lab's list for finding boundaries?
A) The language changes meaning
B) Different rule owners
C) Different rates of change
D) Each database table is a context

<details><summary>Answer</summary>

**D.** That is a common mistake — a context groups rules and language and holds many entities. 📖 🔍 *Heuristics for
finding boundaries*; 🧯.
</details>

**A11.** What is a "polyseme" in a DDD setting?
A) A word with several meanings in different parts of the business (such as "Product", "Customer")
B) A class with several constructors
C) A context with several databases
D) An integration pattern

<details><summary>Answer</summary>

**A.** 📖 🔍 the paragraph after the *"Product" is four concepts* table.
</details>

**A12.** Must subdomains and bounded contexts map 1-to-1?
A) Yes, always
B) Yes, with microservices
C) No; they often match, but one subdomain can become several contexts and vice versa
D) No, they are unrelated

<details><summary>Answer</summary>

**C.** For example Pricing & Promotions might split into 2 contexts as it grows. 📖 🔍 *Problem space vs Solution space*;
`subdomains.md` *Observations*.
</details>

**A13.** What are the two axes of the Core Domain Chart?
A) Business differentiation and model complexity
B) Cost and time
C) Number of developers and lines of code
D) Performance and security

<details><summary>Answer</summary>

**A.** 📖 🔍 the *Core Domain Chart* paragraph; the chart in `subdomains.md`.
</details>

**A14.** What is `ShippableItem.ChargeableWeightKg` for a pillow (0.8 kg, box 60×40×30 cm)?
A) 0.8
B) 72
C) 1
D) 12

<details><summary>Answer</summary>

**D.** max(0.8; 60×40×30/6000 = 12) — a Shipping rule that Catalog and Pricing do not need to know. 📖 🔭;
`ShippableItem.cs`.
</details>

**A15.** In Break & Fix, what does adding `ShippableItem? Shipping` to `Catalog.Product` cause?
A) Nothing, since it is the same project
B) The Catalog context's architecture test turns red
C) A compile error
D) The product price changes

<details><summary>Answer</summary>

**B.** A boundary eroding "for convenience" is stopped by an automated fence. 📖 💥.
</details>

**A16.** Which business model does the Ordering canvas put Ordering in?
A) Compliance enforcer
B) Engagement creator
C) Revenue generator
D) Commodity

<details><summary>Answer</summary>

**C.** Ordering generates revenue directly; Inventory is a compliance enforcer. "Commodity" belongs to the evolution axis,
not the business model. 📖 `canvas-ordering.md`, `canvas-inventory.md`.
</details>

**A17.** Why should the Shared Kernel be as small as possible?
A) C# limits the number of shared classes
B) It runs slowly
C) Nobody is allowed to change it
D) Everything in it forces the contexts to coordinate when it changes — share a lot and you are back to a god model

<details><summary>Answer</summary>

**D.** 📖 🧯 "The SharedKernel keeps growing"; Lab 04 says more about Shared Kernel.
</details>

**A18.** Catalog is classified as supporting. Which approach is suggested for it?
A) CRUD / a headless CMS, no tactical DDD needed
B) Event Sourcing
C) Full DDD with many aggregates
D) Buy a payment gateway

<details><summary>Answer</summary>

**A.** Few rules → anemic/CRUD is enough (as Lab 00 said). 📖 the `subdomains.md` table and *Observations*.
</details>

## Part B — From the 📚 links

**B1.** According to the Core Domain Charts README, what does the chart visualise?
A) System performance
B) Database structure
C) The strategic importance of each (sub)domain or business capability
D) The release schedule

<details><summary>Answer</summary>

**C.** 📖 [Core Domain Charts](https://github.com/ddd-crew/core-domain-charts) — introduction.
</details>

**B2.** According to Core Domain Charts, who usually assesses **complexity** and who assesses **business differentiation**?
A) Engineers assess complexity; product managers / business stakeholders assess differentiation
B) Customers assess both
C) Auditors assess both
D) Product managers assess complexity; engineers assess differentiation

<details><summary>Answer</summary>

**A.** 📖 [Core Domain Charts](https://github.com/ddd-crew/core-domain-charts) — introduction.
</details>

**B3.** According to the README, what can a Core Domain Chart be used to plan when the y-axis is relabelled?
A) Hiring
B) The order of an architecture migration
C) The marketing budget
D) The meeting schedule

<details><summary>Answer</summary>

**B.** 📖 [Core Domain Charts](https://github.com/ddd-crew/core-domain-charts) — *How to Use › Architecture Migration*.
</details>

**B4.** Which complexity clues does Core Domain Charts suggest?
A) Lines of code and number of commits
B) Number of tables and columns
C) Number of users and requests
D) Essential business complexity, accidental technical complexity, operational complexity

<details><summary>Answer</summary>

**D.** 📖 [Core Domain Charts](https://github.com/ddd-crew/core-domain-charts) — *Suggestions for Measuring Complexity and Differentiation*.
</details>

**B5.** Which section does the Bounded Context Canvas recommend filling in first?
A) Name and Purpose, then the other sections in any order
B) Open Questions
C) Verification Metrics
D) Outbound Communication

<details><summary>Answer</summary>

**A.** 📖 [Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas) — *How to Use*.
</details>

**B6.** In the canvas's Strategic Classification section, what are the options for the **business model** question?
A) Core, supporting, generic
B) Genesis, custom built, product, commodity
C) Revenue generator, engagement creator, compliance enforcer
D) Upstream, downstream, partnership

<details><summary>Answer</summary>

**C.** The other two questions are the domain type and the evolution stage (Wardley). 📖 [Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas) — *Section Definitions › Strategic Classification*.
</details>

**B7.** According to the canvas, what are the three message types in Inbound/Outbound Communication?
A) Request, response, error
B) Insert, update, delete
C) Sync, async, batch
D) Command, query, event

<details><summary>Answer</summary>

**D.** The design tips also ask the reverse: "should this command be an event?". 📖 [Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas) — *Inbound Communication › Messages*.
</details>

**B8.** What was the canvas's "Domain Roles" section previously called?
A) Strategic types
B) Model traits
C) Context roles
D) Team types

<details><summary>Answer</summary>

**B.** Example roles: analysis context, execution context. 📖 [Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas) — *Section Definitions › Domain Roles*.
</details>

**B9.** According to Vaadin's *Strategic DDD*, what is the relationship between subdomains and bounded contexts?
A) Always 1-to-1
B) Bounded contexts are in the problem space
C) A subdomain is a kind of bounded context
D) Not necessarily 1-to-1; subdomains are in the problem space, bounded contexts in the solution space

<details><summary>Answer</summary>

**D.** 📖 [DDD Part 1: Strategic DDD](https://vaadin.com/blog/ddd-part-1-strategic-domain-driven-design) — *Introducing Bounded Contexts*.
</details>

**B10.** Which examples does the Vaadin article give for a **generic** subdomain?
A) A file archive and identity management
B) Pricing and promotions
C) Order management
D) Product recommendations

<details><summary>Answer</summary>

**A.** The article also notes the classification can differ from one organisation to another. 📖 [Vaadin](https://vaadin.com/blog/ddd-part-1-strategic-domain-driven-design) — *Subdomains*.
</details>

**B11.** In Microsoft's drone delivery example (*Domain analysis*), which subdomains are **core**?
A) User accounts and call center
B) Invoicing
C) Shipping and drone management
D) Accounting and HR

<details><summary>Answer</summary>

**C.** Invoicing is supporting; user accounts and call center are generic. 📖 [Use domain analysis to model microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/domain-analysis) — *Example: Drone delivery application*.
</details>

**B12.** According to Microsoft's *Domain analysis*, why do scheduling and drone repair need two different models of the
same drone?
A) The two teams use different programming languages
B) One shared model for both needs adds complexity
C) The database does not support it
D) The law requires it

<details><summary>Answer</summary>

**B.** Just like ShopFlow's `Product`: one model per context. 📖 [Domain analysis](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/domain-analysis) — *Define bounded contexts*.
</details>
