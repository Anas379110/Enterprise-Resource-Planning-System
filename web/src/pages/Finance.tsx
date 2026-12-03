import { useCallback, useEffect, useState } from 'react'
import { api } from '../api'
import { useLang } from '../i18n/LangContext'
import { InvoiceForm, useLookups } from '../components/CreateForms'

type Account = { id: string; code: string; name: string; type: string; balance: number }

type Invoice = {
  id: string
  number: string
  customer: string
  status: string
  issueDate: string
  dueDate: string
  total: number
  paid: number
  balance: number
}

type JournalEntry = {
  id: string
  at: string
  memo: string
  balanced: boolean
  lines: { account: string; debit: number; credit: number }[]
}

export default function Finance() {
  const { t } = useLang()
  const { lookups, refresh } = useLookups()
  const [accounts, setAccounts] = useState<Account[] | null>(null)
  const [invoices, setInvoices] = useState<Invoice[]>([])
  const [journal, setJournal] = useState<JournalEntry[]>([])
  const [error, setError] = useState('')
  const [busy, setBusy] = useState('')
  const [payAmount, setPayAmount] = useState<Record<string, string>>({})

  const load = useCallback(() => {
    setError('')
    Promise.all([
      api<Account[]>('/finance/accounts'),
      api<Invoice[]>('/finance/invoices'),
      api<JournalEntry[]>('/finance/journal-entries'),
    ]).then(([a, i, j]) => { setAccounts(a); setInvoices(i); setJournal(j) })
      .catch(e => setError(String(e.message ?? e)))
  }, [])

  useEffect(() => { load() }, [load])

  const post = async (id: string) => {
    setBusy(id + 'post')
    try {
      await api(`/finance/invoices/${id}/post`, { method: 'POST' })
      load()
    } catch (e) {
      setError(String((e as Error).message ?? e))
    } finally {
      setBusy('')
    }
  }

  const addPayment = async (inv: Invoice) => {
    const raw = payAmount[inv.id]
    const amount = Number(raw)
    if (!raw || !Number.isFinite(amount) || amount <= 0) return
    setBusy(inv.id + 'pay')
    try {
      await api(`/finance/invoices/${inv.id}/payments`, {
        method: 'POST',
        body: JSON.stringify({ amount, method: 'BankTransfer' }),
      })
      setPayAmount(p => ({ ...p, [inv.id]: '' }))
      load()
    } catch (e) {
      setError(String((e as Error).message ?? e))
    } finally {
      setBusy('')
    }
  }

  if (error && !accounts) return <p className="error">{error}</p>
  if (!accounts) return <p className="loading">…</p>

  const money = (n: number) => n.toLocaleString(undefined, { style: 'currency', currency: 'USD', maximumFractionDigits: 0 })
  const day = (s: string) => new Date(s).toLocaleDateString()

  return (
    <section>
      {error && <p className="error">{error}</p>}
      <h2>{t.chartOfAccounts}</h2>
      <div className="table-wrap"><table>
        <thead><tr><th>{t.code}</th><th>{t.name}</th><th>{t.type}</th><th>{t.balance}</th></tr></thead>
        <tbody>
          {[...accounts].sort((x, y) => x.code.localeCompare(y.code)).map(a => (
            <tr key={a.id}><td>{a.code}</td><td>{t.v[a.name] ?? a.name}</td><td>{t.v[a.type] ?? a.type}</td><td>{money(a.type === 'Revenue' || a.type === 'Liability' || a.type === 'Equity' ? (a.balance === 0 ? 0 : -a.balance) : a.balance)}</td></tr>
          ))}
        </tbody>
      </table></div>

      <p className="table-note">{t.creditNote}</p>
      <h2>{t.invoices}</h2>
      <div className="table-wrap"><table>
        <thead>
          <tr><th>{t.number}</th><th>{t.customer}</th><th>{t.status}</th><th>{t.issueDate}</th><th>{t.dueDate}</th><th>{t.total}</th><th>{t.paid}</th><th>{t.balance}</th><th>{t.actions}</th></tr>
        </thead>
        <tbody>
          {invoices.map(i => (
            <tr key={i.id}>
              <td>{i.number}</td><td>{i.customer}</td><td>{t.v[i.status] ?? i.status}</td>
              <td>{day(i.issueDate)}</td><td>{day(i.dueDate)}</td>
              <td>{money(i.total)}</td><td>{money(i.paid)}</td><td>{money(i.balance)}</td>
              <td className="row-actions">
                {i.status === 'Draft' && (
                  <button className="ghost" disabled={busy !== ''} onClick={() => post(i.id)}>{t.post}</button>
                )}
                {(i.status === 'Posted' || i.status === 'PartiallyPaid') && (
                  <span className="pay-inline">
                    <input
                      type="number" min="0" step="0.01" placeholder={t.amount}
                      value={payAmount[i.id] ?? ''}
                      onChange={e => setPayAmount(p => ({ ...p, [i.id]: e.target.value }))}
                    />
                    <button className="ghost" disabled={busy !== ''} onClick={() => addPayment(i)}>{t.addPayment}</button>
                  </span>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table></div>

      {lookups && <InvoiceForm lookups={lookups} onDone={() => { load(); refresh() }} />}

      <h2>{t.journalEntries}</h2>
      <div className="table-wrap"><table>
        <thead><tr><th>{t.date}</th><th>{t.memo}</th><th>{t.debit}</th><th>{t.credit}</th></tr></thead>
        <tbody>
          {journal.map(j => (
            <tr key={j.id}>
              <td>{day(j.at)}</td>
              <td>
                {j.memo}
                <div className="journal-lines">
                  {j.lines.map((l, k) => (
                    <div key={k}>{t.v[l.account] ?? l.account}: <bdi>{money(l.debit)}</bdi> / <bdi>{money(l.credit)}</bdi></div>
                  ))}
                </div>
              </td>
              <td>{money(j.lines.reduce((a, l) => a + l.debit, 0))}</td>
              <td>{money(j.lines.reduce((a, l) => a + l.credit, 0))}</td>
            </tr>
          ))}
        </tbody>
      </table></div>
    </section>
  )
}
