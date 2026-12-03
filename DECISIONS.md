# Decisions

Planned and reviewed with the dev engineering agent team
(onetech-dev-engineering-agents): 03-software-architect, 04-database-architect,
10-devops-engineer, 09-security-engineer; review by 18-architecture-reviewer
and 16-database-reviewer.

## D1 - Deployment architecture: modular monolith first
Options: (A) modular monolith with extractable module boundaries,
(B) 2-3 separately deployed services on Render free,
(C) single service without Kubernetes artifacts.
Chosen: A. The portfolio card asks for microservices on Docker + Kubernetes;
no free managed Kubernetes exists, so the system is built so each module is
service-shaped (own schema, own context, interface-only coupling) and ships
validated Kubernetes manifests, while the live deployment stays one reliable
free service. Honest scope note in README.
Pending main's relayed ruling; A is the recommended option.

## D2 - Database: Supabase PostgreSQL
Neon is blocked for this account; Supabase free is the established
replacement and already hosts another project. Render's free Postgres
expires after 30 days, which risks the demo.

## D3 - Cache: Render Key Value (Redis-compatible)
Free tier on the existing Render account, no new third-party account.
The 40 percent response-time claim is demonstrated with measurable
cached vs uncached endpoint timings in the test suite, not asserted.

## D4 - CI/CD: GitHub Actions as the real pipeline
Build, tests, Docker build, and security scans run in Actions. A
Jenkinsfile ships for reference because the card names Jenkins; a free
always-on Jenkins host does not exist, so it is not the live CI
(reduced-scope note in README).

## D5 - Auth: ASP.NET Core Identity + JWT bearer, role-based policies
Matches the booking platform pattern; admin credentials are seeded only
into the private demo environment and never committed.

## D6 - Demo data: fictional company only
Seeded dataset: "Northwind-style" fictional manufacturer (departments,
employees, products, warehouses, customers, invoices) generated in the
seeder; no real personal or business data.

## D7 Cache: Redis via IDistributedCache, memory fallback
Decision: cache through the IDistributedCache abstraction. Redis (StackExchangeRedis)
when REDIS_CONNECTION is set, in-memory distributed cache otherwise so local dev and
CI need no Redis. First cached read: reporting dashboard, 60 second TTL, invalidated
on every write that feeds it (HR, inventory, finance mutations, after transaction
commit). Rationale: abstraction keeps the code host-agnostic; invalidation-after-commit
prevents caching uncommitted state. Revisit when: cached reads spread beyond the
dashboard or TTL staleness becomes visible in the UI.

## D8 Concurrency, numbering and token hardening (architecture review pass 1)
Applied from the first architecture review of the skeleton:
- PurchaseOrder and Invoice carry a Postgres xmin concurrency token; receive,
  post and payment paths load state inside the transaction and map
  DbUpdateConcurrencyException to 409. Payment forces the invoice row into the
  UPDATE so the token is checked even when the status value is unchanged.
- Invoice numbers come from a Postgres sequence (finance.invoice_number_seq)
  instead of a row count; the seeder aligns the sequence with seeded rows.
- JWT validation now pins issuer and audience (JWT_ISSUER/JWT_AUDIENCE,
  defaults erp-api/erp-clients) and tokens carry them.
- Login sits behind a stricter rate-limit policy (10/min per IP).
Deferred to the next pass (P2): posting paths behind an application service
boundary, FK covering indexes, richer input validation attributes,
integration tests over Testcontainers.

## D8 - Database host: shared Supabase project (schemas hr, inventory, finance, identity)
Context: the free Supabase plan allows two active projects per account and both slots
are taken (directory, hms-fictional-isolated-demo). A third project is impossible
without a paid plan or a new account, both ruled out. Render free Postgres expires
after 30 days (D2). Decision: the ERP lives in its own schemas inside the fictional
HMS demo project, under a dedicated database role that owns only those schemas.
EnsureCreated skips a database that already holds tables, so startup probes
identity.users and calls CreateTables when the ERP schema is missing.
Alternatives rejected: pausing a live demo, a new Supabase account (needs approval).

## D9 - Review follow-ups (code and architecture review, Dec 3)
- Leave requests: managers and admins file for anyone, staff only for their own employee record (token email must match).
- Ledger access: Inventory and Finance post journal entries through the ILedgerPosting seam in Infrastructure. Inventory no longer imports Finance types. Missing accounts return a clear 500 error instead of throwing, and an unbalanced entry is refused before save (the IsBalanced guard).
- Redis: the claim that Redis has no code was wrong. Program.cs registers the Redis cache when REDIS_CONNECTION is set and falls back to memory otherwise; controllers invalidate the dashboard key. Docs stay as they are. The live demo runs on the memory fallback (no free Redis slot).
