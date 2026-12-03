# Requirements (v1 scope)

Written with 01-product-manager and 02-business-analyst of the dev
engineering agent team.

## Goal
One launched, bilingual (EN/AR) ERP demo covering the four card modules
with real CRUD, real transactions across modules, and a reporting
dashboard, deployed free and visually at the editorial bar.

## In scope (v1)
- Auth: register/login, roles Admin, Manager, Staff.
- HR: departments, positions, employees; leave request submit + approve.
- Inventory: categories, products, warehouses, stock levels; purchase
  orders; receiving a PO posts stock movements.
- Finance: chart of accounts (seeded), customer invoices; posting an
  invoice writes journal entries; payments against invoices.
- Reporting: dashboard with headcount, leave queue, low-stock items,
  revenue vs receivables, recent movements.
- Demo seeder with fictional company data.

## Out of scope (v1)
Payroll runs, multi-currency, barcode/RFID, custom report builder,
mobile app, real Kubernetes cluster (manifests only).

## Acceptance
- Every card bullet demonstrably true or honestly annotated.
- Tests: domain units, API integration, architecture boundary tests green.
- Security: OWASP basics (parameterized queries via EF, JWT, CORS locked
  to the frontend origin, rate limit on auth, secrets via env only).
- UI: visual gate EN/AR x desktop/mobile against the editorial bar.
