import { useCallback, useEffect, useState, type FormEvent, type ReactNode } from 'react'
import { api } from '../api'
import { useLang } from '../i18n/LangContext'

type Opt = { id: string; name: string; departmentId?: string; unitPrice?: number }
type Lookups = {
  departments: Opt[]; positions: Opt[]; employees: Opt[]; categories: Opt[]
  products: Opt[]; suppliers: Opt[]; customers: Opt[]
}

export function useLookups() {
  const [data, setData] = useState<Lookups | null>(null)
  const refresh = useCallback(() => { api<Lookups>('/lookups').then(setData).catch(() => setData(null)) }, [])
  useEffect(() => { refresh() }, [refresh])
  return { lookups: data, refresh }
}

const today = () => new Date().toISOString().slice(0, 10)

function Shell({ title, onSubmit, error, busy, children }: {
  title: string; onSubmit: (e: FormEvent) => void; error: string; busy: boolean; children: ReactNode
}) {
  const { t } = useLang()
  return (
    <form className="create-form" onSubmit={onSubmit}>
      <h3>{title}</h3>
      <div className="form-grid">{children}</div>
      {error && <p className="error">{error}</p>}
      <button type="submit" disabled={busy}>{t.save}</button>
    </form>
  )
}

function Field({ label, children }: { label: string; children: ReactNode }) {
  return <label className="field"><span>{label}</span>{children}</label>
}

function Select({ value, onChange, options, placeholder }: {
  value: string; onChange: (v: string) => void; options: Opt[]; placeholder: string
}) {
  return (
    <select required value={value} onChange={e => onChange(e.target.value)}>
      <option value="">{placeholder}</option>
      {options.map(o => <option key={o.id} value={o.id}>{o.name}</option>)}
    </select>
  )
}

function useSubmit(path: string, build: () => unknown, onDone: () => void, reset: () => void) {
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true); setError('')
    try {
      await api(path, { method: 'POST', body: JSON.stringify(build()) })
      reset(); onDone()
    } catch (err) {
      setError(String((err as Error).message ?? err))
    } finally { setBusy(false) }
  }
  return { error, busy, submit }
}

export function EmployeeForm({ lookups, onDone }: { lookups: Lookups; onDone: () => void }) {
  const { t } = useLang()
  const [f, setF] = useState({ firstName: '', lastName: '', email: '', hireDate: today(), salary: '', departmentId: '', positionId: '' })
  const set = (k: keyof typeof f) => (v: string) => setF(s => ({ ...s, [k]: v }))
  const { error, busy, submit } = useSubmit('/hr/employees',
    () => ({ ...f, salary: Number(f.salary) }), onDone,
    () => setF(s => ({ ...s, firstName: '', lastName: '', email: '', salary: '', positionId: '' })))
  const positions = lookups.positions.filter(p => !f.departmentId || p.departmentId === f.departmentId)
  return (
    <Shell title={t.newEmployee} onSubmit={submit} error={error} busy={busy}>
      <Field label={t.firstName}><input required value={f.firstName} onChange={e => set('firstName')(e.target.value)} /></Field>
      <Field label={t.lastName}><input required value={f.lastName} onChange={e => set('lastName')(e.target.value)} /></Field>
      <Field label={t.email}><input required type="email" value={f.email} onChange={e => set('email')(e.target.value)} /></Field>
      <Field label={t.hireDate}><input required type="date" value={f.hireDate} onChange={e => set('hireDate')(e.target.value)} /></Field>
      <Field label={t.salary}><input required type="number" min="0" step="0.01" value={f.salary} onChange={e => set('salary')(e.target.value)} /></Field>
      <Field label={t.department}><Select value={f.departmentId} onChange={v => setF(s => ({ ...s, departmentId: v, positionId: '' }))} options={lookups.departments} placeholder={t.choose} /></Field>
      <Field label={t.position}><Select value={f.positionId} onChange={set('positionId')} options={positions} placeholder={t.choose} /></Field>
    </Shell>
  )
}

export function LeaveForm({ lookups, onDone }: { lookups: Lookups; onDone: () => void }) {
  const { t } = useLang()
  const [f, setF] = useState({ employeeId: '', type: 'Annual', startDate: today(), endDate: today(), reason: '' })
  const set = (k: keyof typeof f) => (v: string) => setF(s => ({ ...s, [k]: v }))
  const { error, busy, submit } = useSubmit('/hr/leave-requests',
    () => ({ ...f, reason: f.reason || null }), onDone, () => setF(s => ({ ...s, reason: '' })))
  return (
    <Shell title={t.newLeave} onSubmit={submit} error={error} busy={busy}>
      <Field label={t.employee}><Select value={f.employeeId} onChange={set('employeeId')} options={lookups.employees} placeholder={t.choose} /></Field>
      <Field label={t.type}>
        <select value={f.type} onChange={e => set('type')(e.target.value)}>
          {['Annual', 'Sick', 'Unpaid'].map(x => <option key={x} value={x}>{t.v[x]}</option>)}
        </select>
      </Field>
      <Field label={t.startDate}><input required type="date" value={f.startDate} onChange={e => set('startDate')(e.target.value)} /></Field>
      <Field label={t.endDate}><input required type="date" min={f.startDate} value={f.endDate} onChange={e => set('endDate')(e.target.value)} /></Field>
      <Field label={t.reason}><input value={f.reason} onChange={e => set('reason')(e.target.value)} /></Field>
    </Shell>
  )
}

export function ProductForm({ lookups, onDone }: { lookups: Lookups; onDone: () => void }) {
  const { t } = useLang()
  const [f, setF] = useState({ sku: '', name: '', categoryId: '', unitPrice: '', reorderLevel: '10' })
  const set = (k: keyof typeof f) => (v: string) => setF(s => ({ ...s, [k]: v }))
  const { error, busy, submit } = useSubmit('/inventory/products',
    () => ({ ...f, unitPrice: Number(f.unitPrice), reorderLevel: Number(f.reorderLevel) }), onDone,
    () => setF(s => ({ ...s, sku: '', name: '', unitPrice: '' })))
  return (
    <Shell title={t.newProduct} onSubmit={submit} error={error} busy={busy}>
      <Field label="SKU"><input required value={f.sku} onChange={e => set('sku')(e.target.value)} /></Field>
      <Field label={t.name}><input required value={f.name} onChange={e => set('name')(e.target.value)} /></Field>
      <Field label={t.category}><Select value={f.categoryId} onChange={set('categoryId')} options={lookups.categories} placeholder={t.choose} /></Field>
      <Field label={t.unitPrice}><input required type="number" min="0" step="0.01" value={f.unitPrice} onChange={e => set('unitPrice')(e.target.value)} /></Field>
      <Field label={t.reorderLevel}><input required type="number" min="0" value={f.reorderLevel} onChange={e => set('reorderLevel')(e.target.value)} /></Field>
    </Shell>
  )
}

export function PurchaseOrderForm({ lookups, onDone }: { lookups: Lookups; onDone: () => void }) {
  const { t } = useLang()
  const [f, setF] = useState({ supplierId: '', productId: '', quantity: '1', unitCost: '' })
  const set = (k: keyof typeof f) => (v: string) => setF(s => ({ ...s, [k]: v }))
  const { error, busy, submit } = useSubmit('/inventory/purchase-orders',
    () => ({ supplierId: f.supplierId, lines: [{ productId: f.productId, quantity: Number(f.quantity), unitCost: Number(f.unitCost) }] }),
    onDone, () => setF(s => ({ ...s, quantity: '1', unitCost: '' })))
  return (
    <Shell title={t.newPurchaseOrder} onSubmit={submit} error={error} busy={busy}>
      <Field label={t.supplier}><Select value={f.supplierId} onChange={set('supplierId')} options={lookups.suppliers} placeholder={t.choose} /></Field>
      <Field label={t.product}><Select value={f.productId} onChange={set('productId')} options={lookups.products} placeholder={t.choose} /></Field>
      <Field label={t.quantity}><input required type="number" min="1" value={f.quantity} onChange={e => set('quantity')(e.target.value)} /></Field>
      <Field label={t.unitCost}><input required type="number" min="0" step="0.01" value={f.unitCost} onChange={e => set('unitCost')(e.target.value)} /></Field>
    </Shell>
  )
}

export function InvoiceForm({ lookups, onDone }: { lookups: Lookups; onDone: () => void }) {
  const { t } = useLang()
  const [f, setF] = useState({ customerId: '', issueDate: today(), dueDate: today(), description: '', quantity: '1', unitPrice: '' })
  const set = (k: keyof typeof f) => (v: string) => setF(s => ({ ...s, [k]: v }))
  const { error, busy, submit } = useSubmit('/finance/invoices',
    () => ({ customerId: f.customerId, issueDate: f.issueDate, dueDate: f.dueDate,
      lines: [{ description: f.description, quantity: Number(f.quantity), unitPrice: Number(f.unitPrice) }] }),
    onDone, () => setF(s => ({ ...s, description: '', quantity: '1', unitPrice: '' })))
  return (
    <Shell title={t.newInvoice} onSubmit={submit} error={error} busy={busy}>
      <Field label={t.customer}><Select value={f.customerId} onChange={set('customerId')} options={lookups.customers} placeholder={t.choose} /></Field>
      <Field label={t.issueDate}><input required type="date" value={f.issueDate} onChange={e => set('issueDate')(e.target.value)} /></Field>
      <Field label={t.dueDate}><input required type="date" min={f.issueDate} value={f.dueDate} onChange={e => set('dueDate')(e.target.value)} /></Field>
      <Field label={t.description}><input required value={f.description} onChange={e => set('description')(e.target.value)} /></Field>
      <Field label={t.quantity}><input required type="number" min="1" value={f.quantity} onChange={e => set('quantity')(e.target.value)} /></Field>
      <Field label={t.unitPrice}><input required type="number" min="0" step="0.01" value={f.unitPrice} onChange={e => set('unitPrice')(e.target.value)} /></Field>
    </Shell>
  )
}
