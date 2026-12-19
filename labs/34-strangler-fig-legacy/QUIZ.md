# Lab 34 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Why did ShopFlow refuse a big-bang rewrite of the legacy app?
A) The running system is its own specification: a rewrite must re-guess every behaviour, delivers value only on cutover day, and puts all the risk on that one day
B) Rewrites are forbidden in .NET 10
C) The legacy app uses SQLite
D) The new modules cannot talk HTTP

<details><summary>Answer</summary>

**A.** 📖 🎫 and 🔍 "Big-bang rewrite fails because the old system is the spec"; 🎤 2.
</details>

**A2.** What is the strangler facade in this lab?
A) A database trigger
B) A change to every legacy controller
C) A new microservice with its own database
D) Endpoints in the new host that keep the legacy URLs: owned routes are answered by the new code (through an ACL), the rest are forwarded to the legacy app by YARP

<details><summary>Answer</summary>

**D.** 📖 🛠️ diagram and step 2.
</details>

**A3.** What is the seam used to put the new code in front of the legacy app?
A) A shared SQLite file
B) The legacy app's HTTP contract: the facade sits between the clients and the legacy app without changing the legacy logic
C) The legacy DbContext
D) The legacy Program class

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 1; 🎤 3.
</details>

**A4.** Which single change was made inside the legacy app?
A) Its database was moved to PostgreSQL
B) Its stock check was fixed
C) A `LegacyEntryPoint` marker type, so a test project can host both web apps (both generated `Program` classes are public since .NET 10)
D) Its controllers were moved to the new host

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 1; 🧯 row 1 (CS0433, extern alias).
</details>

**A5.** Why does an architecture test forbid the new code from referencing the `ShopFlow.Legacy` project?
A) It is written in another language
B) NuGet cannot restore it
C) The project is too big
D) Reusing its entities or DbContext 'just for now' would weld the new code to the old one, and the legacy app could never be switched off; the two talk over HTTP only

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 1; test `The_new_code_never_references_the_legacy_app`.
</details>

**A6.** What does 'step 0' (`Strangler:Stock = Legacy`) prove?
A) That a facade which owns nothing is transparent: every legacy URL is forwarded and every behaviour, even the overselling bug, is unchanged
B) That the new stock rules work
C) That the legacy app can be switched off
D) That YARP is faster than the legacy app

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 2; test `Step_0_a_facade_that_owns_nothing_changes_nothing_not_even_the_bugs`.
</details>

**A7.** Why does the facade forward with an `HttpMessageInvoker` built from `IHttpMessageHandlerFactory` (client name "legacy")?
A) It enables retries automatically
B) HttpClient cannot send POST requests
C) The factory caches responses
D) HttpClient buffers responses; and a named handler lets the tests swap in the TestServer handler without changing the facade

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 2.
</details>

**A8.** Why is the proxy handler created with `UseCookies = false`?
A) YARP requires it to start
B) The legacy app uses no cookies
C) A proxy must not store cookies from one user's response and send them with another user's request
D) Cookies are slow

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 2; 🧯 row 4.
</details>

**A9.** How does the facade answer `GET /api/products` once stock is owned by the new code?
A) It forwards the request untouched
B) It returns 410 Gone
C) Response composition: it takes the legacy list and replaces ONLY `stock` with Inventory's Available; every other field passes through untouched
D) It builds the list from Catalog and Inventory only

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 3; 💥 1.
</details>

**A10.** Why does the ACL read the legacy JSON as `JsonObject`/`JsonArray` instead of typed DTOs?
A) DTOs are slower
B) The legacy app returns XML
C) A DTO would silently drop every field the facade does not know about (weightKg, isActive…); raw JSON forwards what the facade does not own
D) System.Text.Json cannot read DTOs

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 3 "ACL details"; 💥 1; 🧯 row 5.
</details>

**A11.** What does `POST /api/orders` do through the facade when stock is New?
A) Map productId → SKU, check shortages (409 before the legacy app sees anything), forward, read the new id, then HoldStock for it; if the hold fails, cancel the legacy order again and answer 409
B) It reserves stock with a 15-minute expiry through RabbitMQ
C) It writes the order to the new Ordering module
D) It forwards and then adjusts stock

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 3 table.
</details>

**A12.** Why is the order cancelled again in the legacy app when the hold is refused?
A) The shortage check is not a lock: two requests can both pass it; the hold after the legacy save is the real decision, and the loser's legacy order must be undone (a compensation)
B) To free disk space
C) The legacy app requires it
D) To trigger an email

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 3; test `An_order_that_loses_the_race_for_the_last_unit_is_cancelled_again_in_the_legacy_app`.
</details>

**A13.** How does the facade treat the marketplace import door?
A) It forwards the batch untouched
B) It moves the import to the new Ordering module
C) It rejects the whole batch if one order is short
D) Same stock rule as the web door: each marketplace order is forwarded on its own, unknown SKUs are still left to the legacy app, short orders are skipped and listed in `X-Stock-Refused`

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 3 table; test `Both_doors_obey_the_same_stock_rule`.
</details>

**A14.** Cancelling an order placed BEFORE the cutover: what does the facade do with the stock?
A) ReleaseHold returns 0 (the order holds nothing), so it receives the units back with ReceiveStock: the initial load had already counted them as sold
B) It adjusts the legacy column
C) Nothing
D) It forwards only

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 3 and step 4; test `Cancelling_an_order_placed_before_the_cutover_brings_its_units_back_as_a_receipt`.
</details>

**A15.** Why is `LegacyIds.Order(42)` a deterministic Guid?
A) The same legacy id always gives the same hold id: no mapping table to keep in sync, and retries and cancels always find the right hold
B) For security
C) Marten requires it
D) Guids must be sequential

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 3 "ACL details"; ⚖️ "Ids: mapping table or deterministic id?".
</details>

**A16.** After the cutover, what is the dry-run stock sync for?
A) Copying the legacy numbers into Inventory every night
B) Deleting old orders
C) Reconciliation: both stores must agree; a drift points at a path that went around the facade (a script, a forgotten endpoint, an old bug) — a place to look, not an order to obey
D) Rebuilding projections

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 4; 🧯 row 8.
</details>

**A17.** What is the unit of migration this lab argues for?
A) One controller
B) A capability: the reads AND all the write doors of one piece of data, switched together
C) One database table
D) One endpoint at a time, in any order

<details><summary>Answer</summary>

**B.** 📖 🔍 last part; ⚖️ "Unit of migration"; 🎤 11; 💥 2.
</details>

**A18.** In the behaviour comparison table, what turns the test red?
A) Only a 5xx status
B) Only a slower response
C) Any difference at all
D) A difference between the legacy transcript and the facade transcript that is NOT in the list of intended differences (or an intended difference that disappears)

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 5; `IntendedDifferences`.
</details>

## Part B — From the 📚 links

**B1.** Where did Martin Fowler get the strangler fig metaphor?
A) From the Azure documentation
B) From a book on gardening
C) From strangler figs he saw in the rain forests of Queensland on a 2001 vacation
D) From a talk by Eric Evans

<details><summary>Answer</summary>

**C.** 📚 Fowler, Strangler Fig (https://martinfowler.com/bliki/StranglerFigApplication.html).
</details>

**B2.** Why did Fowler retitle the post to 'Strangler Fig Application'?
A) For search engines
B) Because the pattern changed
C) To stress the botanical origin, because 'strangler' alone had violent connotations
D) Because Azure renamed it

<details><summary>Answer</summary>

**C.** 📚 Fowler, Strangler Fig (https://martinfowler.com/bliki/StranglerFigApplication.html).
</details>

**B3.** What does Fowler say about 'transitional architecture' (the code that lets old and new coexist)?
A) It is only needed for databases
B) It is temporary and costs effort, but its reduced risk and earlier value outweigh that cost
C) It should be avoided at all costs
D) It should become the permanent architecture

<details><summary>Answer</summary>

**B.** 📚 Fowler, Strangler Fig (https://martinfowler.com/bliki/StranglerFigApplication.html).
</details>

**B4.** Besides understanding outcomes and delivering the parts, which other two activities does Fowler list?
A) Deciding how to break the problem into smaller parts, and changing the organization to allow this on an ongoing basis
B) Hiring a new team and rewriting the UI
C) Choosing a cloud and a database
D) Writing a full specification and freezing the old code

<details><summary>Answer</summary>

**A.** 📚 Fowler, Strangler Fig (https://martinfowler.com/bliki/StranglerFigApplication.html).
</details>

**B5.** What are the four phases of the Strangler Fig pattern in the Azure guidance?
A) Design, build, test, release
B) Copy the database, rewrite, switch, delete
C) Freeze, rewrite, migrate, celebrate
D) Introduce the façade; shift requests incrementally; decommission the legacy system; remove the façade

<details><summary>Answer</summary>

**D.** 📚 Azure, Strangler Fig pattern (https://learn.microsoft.com/en-us/azure/architecture/patterns/strangler-fig).
</details>

**B6.** Which risk of the façade does the Azure guidance warn about?
A) It cannot forward POST requests
B) It must be written in Java
C) It must keep up with the migration and must not become a single point of failure or a performance bottleneck
D) It may be too cheap

<details><summary>Answer</summary>

**C.** 📚 Azure, Strangler Fig pattern (https://learn.microsoft.com/en-us/azure/architecture/patterns/strangler-fig).
</details>

**B7.** According to Azure, when is the Strangler Fig pattern NOT suitable?
A) When there is a database
B) When the system is large and must keep running
C) When requests can't be intercepted, when the system is small and simple to replace, or when the original must be decommissioned quickly
D) When the team uses .NET

<details><summary>Answer</summary>

**C.** 📚 Azure, Strangler Fig pattern (https://learn.microsoft.com/en-us/azure/architecture/patterns/strangler-fig).
</details>

**B8.** For extracting data, what does the Azure guidance suggest for the initial load and the ongoing sync?
A) Manual copy and email
B) Dual-write from the UI
C) ETL for the initial load, change data capture (CDC) for synchronization, and validating consistency before cutover
D) Backups restored nightly

<details><summary>Answer</summary>

**C.** 📚 Azure, Strangler Fig pattern (https://learn.microsoft.com/en-us/azure/architecture/patterns/strangler-fig).
</details>

**B9.** What are the steps of Branch By Abstraction, as Fowler describes them?
A) Create an abstraction over the current supplier; move all clients to it; build a new supplier behind it and switch clients over; remove the old supplier (and maybe the abstraction)
B) Copy the code, edit the copy, delete the original
C) Branch, code, merge
D) Write tests, freeze the trunk, release

<details><summary>Answer</summary>

**A.** 📚 Fowler, Branch By Abstraction (https://martinfowler.com/bliki/BranchByAbstraction.html).
</details>

**B10.** Which capabilities does the YARP docs page say `IHttpForwarder` does NOT include?
A) Streaming the body
B) Copying headers
C) Routing, load balancing, affinity and retries: with direct forwarding the app is responsible for them
D) Sending requests and relaying responses

<details><summary>Answer</summary>

**C.** 📚 YARP Direct Forwarding (https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/yarp/direct-forwarding).
</details>

**B11.** Why do the YARP docs tell you to use `HttpMessageInvoker` rather than `HttpClient` for forwarding?
A) HttpClient buffers responses by default
B) HttpClient cannot be reused
C) HttpClient is obsolete
D) HttpMessageInvoker supports HTTP/3 only

<details><summary>Answer</summary>

**A.** 📚 YARP Direct Forwarding (https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/yarp/direct-forwarding).
</details>

**B12.** What is the purpose of a characterization test, according to Michael Feathers?
A) To check the behaviour you wish your system had
B) To measure performance
C) To document the system's actual behaviour (production code becomes its own specification); the hardest part is breaking dependencies so it can run in a harness
D) To replace code review

<details><summary>Answer</summary>

**C.** 📚 Feathers, Characterization Testing (https://michaelfeathers.silvrback.com/characterization-testing).
</details>
