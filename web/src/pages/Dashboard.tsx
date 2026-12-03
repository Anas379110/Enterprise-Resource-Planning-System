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

export default function Dashboard() {
  const { t } = useLang()
  const [data, setData] = useState<DashboardData | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    api<DashboardData>('/reporting/dashboard').then(setData).catch(e => setError(String(e.message ?? e)))
  }, [])

  if (error) return <p className="error">{error}</p>
  if (!data) return <p className="loading">…</p>

  const money = (n: number) => n.toLocaleString(undefined, { style: 'currency', currency: 'USD', maximumFractionDigits: 0 })

  return (
    <section>
      <div className="stat-grid">
        <div className="stat"><span>{t.headcount}</span><strong>{data.headcount}</strong></div>
        <div className="stat"><span>{t.pendingLeave}</span><strong>{data.pendingLeave}</strong></div>
        <div className="stat"><span>{t.revenue}</span><strong>{money(data.revenue)}</strong></div>
        <div className="stat"><span>{t.receivables}</span><strong>{money(data.receivables)}</strong></div>
      </div>
      <h2>{t.lowStock}</h2>
      <table>
        <thead><tr><th>SKU</th><th>{t.inventory}</th><th>{t.onHand}</th><th>{t.reorderLevel}</th></tr></thead>
        <tbody>
          {data.lowStock.map(p => (
            <tr key={p.sku}><td>{p.sku}</td><td>{p.name}</td><td>{p.total}</td><td>{p.reorderLevel}</td></tr>
          ))}
        </tbody>
      </table>
      <h2>{t.recentMovements}</h2>
      <table>
        <thead><tr><th>SKU</th><th>{t.change}</th><th>{t.reason}</th><th>{t.date}</th></tr></thead>
        <tbody>
          {data.recentMovements.map((m, i) => (
            <tr key={i}><td>{m.sku}</td><td>{m.delta > 0 ? `+${m.delta}` : m.delta}</td><td>{m.reason}</td><td>{new Date(m.at).toLocaleDateString()}</td></tr>
          ))}
        </tbody>
      </table>
      {data.recentMovements.length === 0 && <p className="loading">{t.noMovements}</p>}
    </section>
  )
}
