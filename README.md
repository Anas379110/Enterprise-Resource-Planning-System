# Enterprise Resource Planning (ERP) System
**Enterprise Resource Planning (ERP) System** · Category: Software Engineering

Live: https://lumina-erp-web.onrender.com/ (English and Arabic, desktop and mobile)

## Project Overview
An integrated ERP covering HR, Inventory, Finance and Reporting for a small manufacturer. Five ASP.NET Core services (identity, HR, inventory, finance and a YARP reverse-proxy gateway) share one PostgreSQL database, each in its own schema. A React front end talks only to the gateway, in English and Arabic with full RTL support.

## Modules
- Identity: JWT sign-in with Admin, Manager and Staff roles.
- HR: departments, employees, leave requests with approval. Staff file leave only for themselves.
- Inventory: products, warehouses, stock levels and movements, suppliers, purchase orders. Receiving an order updates stock and posts the ledger entry in one transaction.
- Finance: chart of accounts, invoices, payments, balanced journal entries.
- Reporting: dashboard with headcount, pending leave, revenue, receivables, low stock and recent movements.

## Engineering
- One Docker image per service, Kubernetes manifests in `k8s/`.
- CI on GitHub Actions: restore, build, unit and architecture tests, dependency vulnerability audit, one Docker build per service, kubeconform validation of the manifests and a kind-cluster apply, plus the web build. The Jenkinsfile is executed on Jenkins running in a container inside CI (ephemeral GitHub Actions runner, no standing Jenkins server) and passes the same stages: Restore, Build, Test, Docker, Manifests.
- Deployed on Render (free tier) as five Docker services in Frankfurt plus two static sites (production and preview) built from `web/`. PostgreSQL on Supabase with one schema per service. Cache on Upstash Redis: the combined dashboard payload is cached for 60 seconds (verified against the live keyspace).
- Free-tier instances sleep after about 15 minutes idle; the first request after idle took 13 to 24 seconds per service in measurement, warm responses around 0.3 seconds.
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
