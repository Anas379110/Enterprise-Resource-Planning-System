# Enterprise Resource Planning (ERP) System
**Enterprise Resource Planning (ERP) System** · Category: Software Engineering

Live: https://lumina-erp-web.onrender.com/ (English and Arabic, desktop and mobile)

## Project Overview
An integrated ERP covering HR, Inventory, Finance and Reporting for a small manufacturer. Four modules share one PostgreSQL database, each in its own schema, behind one ASP.NET Core API and a React front end.

## Modules
- Identity: JWT sign-in with Admin, Manager and Staff roles.
- HR: departments, employees, leave requests with approval. Staff file leave only for themselves.
- Inventory: products, warehouses, stock levels and movements, suppliers, purchase orders. Receiving an order updates stock and posts the ledger entry in one transaction.
- Finance: chart of accounts, invoices, payments, balanced journal entries.
- Reporting: dashboard with headcount, pending leave, revenue, receivables, low stock and recent movements.

## Engineering
- Docker for the API and the web app, Kubernetes manifests in `k8s/`.
- CI on GitHub Actions (build, unit tests, architecture tests), plus a Jenkinsfile.
- Redis cache when `REDIS_CONNECTION` is set, in-memory cache otherwise.
- Optimistic concurrency on invoices and purchase orders, rate limiting, CORS allow-list.
- Architecture rules checked by tests: modules do not reference each other's entities.
- Decisions and trade-offs are in [DECISIONS.md](./DECISIONS.md), design in [ARCHITECTURE.md](./ARCHITECTURE.md).

## Role
Software Engineer: designed the architecture and built the core components, deployment and automation.

## Technologies Used
C#, ASP.NET Core, React, PostgreSQL, Docker, Kubernetes, Redis

Details in [TECHSTACK.md](./TECHSTACK.md).

## Run locally
`docker compose up` in `api/` starts the API, PostgreSQL and Redis. The web app lives in `web/` (`npm ci && npm run dev`, set `VITE_API_URL`). Seed users get their passwords from the `ADMIN_PASSWORD` and `MANAGER_PASSWORD` environment variables.
