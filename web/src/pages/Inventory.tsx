import { useCallback, useEffect, useState } from 'react'
import { api } from '../api'
import { useLang } from '../i18n/LangContext'
import { ProductForm, PurchaseOrderForm, useLookups } from '../components/CreateForms'

type Product = {
  id: string
  sku: string
  name: string
  category: string
  unitPrice: number
  reorderLevel: number
  stock: { warehouse: string; quantity: number }[]
}

type Warehouse = { id: string; name: string; location: string; stock: { sku: string; quantity: number }[] }

type PurchaseOrder = {
  id: string
  supplier: string
  status: string
  createdAt: string
  lines: { sku: string; quantity: number; unitCost: number }[]
  total: number
}

export default function Inventory() {
  const { t } = useLang()
  const { lookups, refresh } = useLookups()
  const [products, setProducts] = useState<Product[] | null>(null)
  const [warehouses, setWarehouses] = useState<Warehouse[]>([])
  const [orders, setOrders] = useState<PurchaseOrder[]>([])
  const [error, setError] = useState('')
  const [busy, setBusy] = useState('')
  const [warehouseId, setWarehouseId] = useState('')

  const load = useCallback(() => {
    setError('')
    Promise.all([
      api<Product[]>('/inventory/products'),
      api<Warehouse[]>('/inventory/warehouses'),
      api<PurchaseOrder[]>('/inventory/purchase-orders'),
    ]).then(([p, w, o]) => {
      setProducts(p); setWarehouses(w); setOrders(o)
      if (!warehouseId && w.length > 0) setWarehouseId(w[0].id)
    }).catch(e => setError(String(e.message ?? e)))
  }, [warehouseId])

  useEffect(() => { load() }, []) // eslint-disable-line react-hooks/exhaustive-deps

  const receive = async (id: string) => {
    if (!warehouseId) return
    setBusy(id)
    try {
      await api(`/inventory/purchase-orders/${id}/receive?warehouseId=${warehouseId}`, { method: 'POST' })
      load()
    } catch (e) {
      setError(String((e as Error).message ?? e))
    } finally {
      setBusy('')
    }
  }

  if (error && !products) return <p className="error">{error}</p>
  if (!products) return <p className="loading">…</p>

  const money = (n: number) => n.toLocaleString(undefined, { style: 'currency', currency: 'USD', maximumFractionDigits: 0 })
  const day = (s: string) => new Date(s).toLocaleDateString()
  const stockTotal = (p: Product) => p.stock.reduce((a, s) => a + s.quantity, 0)

  return (
    <section>
      {error && <p className="error">{error}</p>}
      <h2>{t.products}</h2>
      <div className="table-wrap"><table>
        <thead>
          <tr><th>SKU</th><th>{t.name}</th><th>{t.category}</th><th>{t.unitPrice}</th><th>{t.stock}</th><th>{t.reorderLevel}</th></tr>
        </thead>
        <tbody>
          {products.map(p => (
            <tr key={p.id} className={stockTotal(p) <= p.reorderLevel ? 'low' : ''}>
              <td>{p.sku}</td><td>{p.name}</td><td>{p.category}</td>
              <td>{money(p.unitPrice)}</td><td>{stockTotal(p)}</td><td>{p.reorderLevel}</td>
            </tr>
          ))}
        </tbody>
      </table></div>

      {lookups && <ProductForm lookups={lookups} onDone={() => { load(); refresh() }} />}

      <h2>{t.warehouses}</h2>
      <div className="table-wrap"><table>
        <thead><tr><th>{t.name}</th><th>{t.location}</th><th>{t.skusInStock}</th></tr></thead>
        <tbody>
          {warehouses.map(w => (
            <tr key={w.id}><td>{w.name}</td><td>{w.location}</td><td>{w.stock.length}</td></tr>
          ))}
        </tbody>
      </table></div>

      <h2>{t.purchaseOrders}</h2>
      <p className="field-inline">
        <label>{t.receiveInto}</label>
        <select value={warehouseId} onChange={e => setWarehouseId(e.target.value)}>
          {warehouses.map(w => <option key={w.id} value={w.id}>{w.name}</option>)}
        </select>
      </p>
      <div className="table-wrap"><table>
        <thead>
          <tr><th>{t.supplier}</th><th>{t.status}</th><th>{t.created}</th><th>{t.lines}</th><th>{t.total}</th><th>{t.actions}</th></tr>
        </thead>
        <tbody>
          {orders.map(o => (
            <tr key={o.id}>
              <td>{o.supplier}</td><td>{t.v[o.status] ?? o.status}</td><td>{day(o.createdAt)}</td>
              <td>{o.lines.map(l => `${l.sku} ×${l.quantity}`).join(', ')}</td>
              <td>{money(o.total)}</td>
              <td className="row-actions">
                {o.status !== 'Received' && o.status !== 'Cancelled' && (
                  <button className="ghost" disabled={busy !== ''} onClick={() => receive(o.id)}>{t.receive}</button>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table></div>
      {lookups && <PurchaseOrderForm lookups={lookups} onDone={() => { load(); refresh() }} />}
    </section>
  )
}
