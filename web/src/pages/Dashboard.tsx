import { useEffect, useState } from 'react'
import { api } from '../api'
import { useLang } from '../i18n/LangContext'

type DashboardData = {
  headcount: number
  pendingLeave: number
  lowStock: { sku: string; name: string; total: number; reorderLevel: number }[]
  revenue: number
  receivables: number
  recentMovements: { sku: string; delta: number; reason: string; at: string }[]
}
type Product = { sku: string; category: string; reorderLevel: number; stock: { quantity: number }[] }
type Department = { name: string; employees: number }
type Invoice = { number: string; customer: string; status: string; issueDate: string; total: number; balance: number }
type PurchaseOrder = { id: string; supplier: string; status: string; createdAt: string; total: number }
type Leave = { id: string; employee: string; type: string; status: string; startDate: string }
type Extra = { products: Product[]; departments: Department[]; invoices: Invoice[]; orders: PurchaseOrder[]; leave: Leave[] }

const money = (n: number) => n.toLocaleString(undefined, { style: 'currency', currency: 'USD', maximumFractionDigits: 0 })

function Bars({ rows, unit, fmt }: { rows: { label: string; value: number; warn?: boolean }[]; unit?: string; fmt?: (n: number) => string }) {
  const max = Math.max(1, ...rows.map(r => r.value))
  return (
    <ul className="bars">
      {rows.map(r => (
        <li key={r.label}>
          <span className="bar-label">{r.label}</span>
          <span className="bar-track"><span className={r.warn ? 'bar-fill warn' : 'bar-fill'} style={{ width: `${(r.value / max) * 100}%` }} /></span>
          <span className="bar-value">{fmt ? fmt(r.value) : r.value}{unit ? ` ${unit}` : ''}</span>
        </li>
      ))}
    </ul>
  )
}

export default function Dashboard() {
  const { t } = useLang()
  const [data, setData] = useState<DashboardData | null>(null)
  const [extra, setExtra] = useState<Extra | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    api<DashboardData>('/reporting/dashboard').then(setData).catch(e => setError(String(e.message ?? e)))
    Promise.all([
      api<Product[]>('/inventory/products'),
      api<Department[]>('/hr/departments'),
      api<Invoice[]>('/finance/invoices'),
      api<PurchaseOrder[]>('/inventory/purchase-orders'),
      api<Leave[]>('/hr/leave-requests'),
    ]).then(([products, departments, invoices, orders, leave]) => setExtra({ products, departments, invoices, orders, leave }))
      .catch(() => setExtra({ products: [], departments: [], invoices: [], orders: [], leave: [] }))
  }, [])

  if (error) return <p className="error">{error}</p>
  if (!data) return <div className="skeleton-grid" aria-busy="true"><span /><span /><span /><span /></div>

  const openInvoices = extra?.invoices.filter(i => i.balance > 0).length ?? 0
  const byCategory = new Map<string, number>()
  extra?.products.forEach(p => byCategory.set(p.category, (byCategory.get(p.category) ?? 0) + p.stock.reduce((a, s) => a + s.quantity, 0)))
  const byStatus = new Map<string, number>()
  extra?.invoices.forEach(i => byStatus.set(i.status, (byStatus.get(i.status) ?? 0) + i.total))
  const collected = Math.max(0, data.revenue - data.receivables)
  const total = Math.max(1, collected + data.receivables)

  const activity = extra ? [
    ...extra.invoices.map(i => ({ at: i.issueDate, kind: t.actInvoice, text: `${i.number} · ${i.customer}`, value: money(i.total) })),
    ...extra.orders.map(o => ({ at: o.createdAt, kind: t.actPurchase, text: `${o.supplier} · ${o.status}`, value: money(o.total) })),
    ...extra.leave.map(l => ({ at: l.startDate, kind: t.actLeave, text: `${l.employee} · ${l.type} · ${l.status}`, value: '' })),
  ].sort((a, b) => +new Date(b.at) - +new Date(a.at)).slice(0, 6) : []

  return (
    <section>
      <div className="stat-grid">
        <div className="stat"><span>{t.headcount}</span><strong>{data.headcount}</strong><small>{extra ? `${extra.departments.length} ${t.inDepartments}` : '\u00a0'}</small></div>
        <div className="stat"><span>{t.pendingLeave}</span><strong>{data.pendingLeave}</strong><small>{t.awaitingApproval}</small></div>
        <div className="stat"><span>{t.revenue}</span><strong>{money(data.revenue)}</strong><small>{money(collected)} {t.collected.toLowerCase()}</small></div>
        <div className="stat"><span>{t.receivables}</span><strong>{money(data.receivables)}</strong><small>{extra ? `${t.openInvoices}: ${openInvoices}` : '\u00a0'}</small></div>
      </div>

      <div className="panel-grid">
        <div className="panel">
          <h2>{t.cashPosition}</h2>
          <div className="split" role="img" aria-label={`${t.collected} ${money(collected)}, ${t.outstanding} ${money(data.receivables)}`}>
            <span className="split-a" style={{ width: `${(collected / total) * 100}%` }} />
            <span className="split-b" style={{ width: `${(data.receivables / total) * 100}%` }} />
          </div>
          <p className="legend"><i className="dot a" />{t.collected} {money(collected)} <i className="dot b" />{t.outstanding} {money(data.receivables)}</p>
        </div>
        <div className="panel">
          <h2>{t.headcountByDept}</h2>
          {extra ? <Bars rows={extra.departments.map(d => ({ label: d.name, value: d.employees }))} /> : <p className="loading">…</p>}
        </div>
        <div className="panel">
          <h2>{t.stockByCategory}</h2>
          {extra ? <Bars unit={t.unitsOnHand} rows={[...byCategory.entries()].map(([label, value]) => ({ label, value }))} /> : <p className="loading">…</p>}
        </div>
        <div className="panel">
          <h2>{t.invoicesByStatus}</h2>
          {extra ? <Bars fmt={money} rows={[...byStatus.entries()].map(([label, value]) => ({ label, value: Math.round(value) }))} /> : <p className="loading">…</p>}
        </div>
        <div className="panel">
          <h2>{t.lowStock}</h2>
          {data.lowStock.length === 0 ? <p className="loading">{t.allStocked}</p> : (
            <Bars unit={t.belowReorder} rows={data.lowStock.map(p => ({ label: `${p.name} (${p.sku})`, value: Math.max(0, p.reorderLevel - p.total), warn: true }))} />
          )}
        </div>
      </div>

      <h2>{t.recentActivity}</h2>
      {extra && activity.length === 0 ? <p className="loading">{t.noActivity}</p> : (
        <ul className="feed">
          {activity.map((a, i) => (
            <li key={i}><span className="feed-kind">{a.kind}</span><span className="feed-text">{a.text}</span><span className="feed-val">{a.value}</span><time>{new Date(a.at).toLocaleDateString()}</time></li>
          ))}
        </ul>
      )}

      <h2>{t.recentMovements}</h2>
      {data.recentMovements.length === 0 ? <p className="empty-note">{t.noMovements}</p> : (
        <table>
          <thead><tr><th>SKU</th><th>{t.change}</th><th>{t.reason}</th><th>{t.date}</th></tr></thead>
          <tbody>
            {data.recentMovements.map((m, i) => (
              <tr key={i}><td>{m.sku}</td><td>{m.delta > 0 ? `+${m.delta}` : m.delta}</td><td>{m.reason}</td><td>{new Date(m.at).toLocaleDateString()}</td></tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  )
}
