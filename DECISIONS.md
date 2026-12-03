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
