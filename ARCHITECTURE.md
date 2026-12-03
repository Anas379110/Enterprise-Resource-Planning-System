# Architecture

ERP platform: one deployable backend with hard internal module boundaries
(modular monolith), designed so any module can be extracted into a separate
service without changing its contracts.

## Modules
| Module | Owns | Key entities |
| --- | --- | --- |
| Identity & Access | users, roles, permissions | User, Role, Permission |
| HR | people and time | Employee, Department, Position, LeaveRequest, AttendanceRecord |
| Inventory | stock and purchasing | Product, Category, Warehouse, StockLevel, StockMovement, Supplier, PurchaseOrder |
| Finance | money and documents | Account, JournalEntry, Invoice, Payment, Customer, Vendor |
| Reporting | read models over the other modules | dashboard projections, no owned writes |

Module rules: each module owns its database schema (one shared ErpDbContext, per-module schema namespaces; a per-module DbContext split is deferred until a module needs independent scaling),
talks to other modules only through public application interfaces, and never
reads another module's tables directly. Cross-module events (e.g.
PurchaseOrderReceived -> stock increase -> journal posting) go through an
in-process mediator so they can become outbox messages if a module is
extracted later.

## Runtime view
React SPA -> ASP.NET Core 8 API (controllers per module) -> PostgreSQL.
Redis sits in front of read-heavy endpoints (catalogs, dashboards) with
explicit invalidation on writes.

## Deployment view
- Live (free tier): Render web service (Docker) + Supabase PostgreSQL +
  Render Key Value (Redis-compatible).
- Local: docker compose with api, postgres, redis.
- Kubernetes: manifests under k8s/ (deployments, services, config,
  hpa), validated with kubectl client dry-run and runnable on minikube;
  no live cloud cluster on the free tier.

## Testing
Unit tests per module (domain + application), integration tests over the
API with Testcontainers (postgres), architecture tests enforcing module
boundaries (entities never reference another module's entities).
