import { useCallback, useEffect, useState } from 'react'
import { api } from '../api'
import { useLang } from '../i18n/LangContext'
import { EmployeeForm, LeaveForm, useLookups } from '../components/CreateForms'

type Employee = {
  id: string
  firstName: string
  lastName: string
  email: string
  hireDate: string
  salary: number
  department: string
  position: string
}

type Department = { id: string; name: string; positions: number; employees: number }

type LeaveRequest = {
  id: string
  employee: string
  type: string
  status: string
  startDate: string
  endDate: string
  reason: string | null
}

export default function Hr() {
  const { t } = useLang()
  const { lookups, refresh } = useLookups()
  const [employees, setEmployees] = useState<Employee[] | null>(null)
  const [departments, setDepartments] = useState<Department[]>([])
  const [leave, setLeave] = useState<LeaveRequest[]>([])
  const [error, setError] = useState('')
  const [busy, setBusy] = useState('')

  const load = useCallback(() => {
    setError('')
    Promise.all([
      api<Employee[]>('/hr/employees'),
      api<Department[]>('/hr/departments'),
      api<LeaveRequest[]>('/hr/leave-requests'),
    ]).then(([e, d, l]) => { setEmployees(e); setDepartments(d); setLeave(l) })
      .catch(e => setError(String(e.message ?? e)))
  }, [])

  useEffect(() => { load() }, [load])

  const act = async (id: string, action: 'approve' | 'reject') => {
    setBusy(id + action)
    try {
      await api(`/hr/leave-requests/${id}/${action}`, { method: 'POST' })
      load()
    } catch (e) {
      setError(String((e as Error).message ?? e))
    } finally {
      setBusy('')
    }
  }

  if (error && !employees) return <p className="error">{error}</p>
  if (!employees) return <p className="loading">…</p>

  const money = (n: number) => n.toLocaleString(undefined, { style: 'currency', currency: 'USD', maximumFractionDigits: 0 })
  const day = (s: string) => new Date(s).toLocaleDateString()

  return (
    <section>
      {error && <p className="error">{error}</p>}
      <h2>{t.departments}</h2>
      <div className="table-wrap"><table>
        <thead><tr><th>{t.name}</th><th>{t.positions}</th><th>{t.employees}</th></tr></thead>
        <tbody>
          {departments.map(d => (
            <tr key={d.id}><td>{d.name}</td><td>{d.positions}</td><td>{d.employees}</td></tr>
          ))}
        </tbody>
      </table></div>

      <h2>{t.employees}</h2>
      <div className="table-wrap"><table>
        <thead>
          <tr><th>{t.name}</th><th>{t.email}</th><th>{t.department}</th><th>{t.position}</th><th>{t.hireDate}</th><th>{t.salary}</th></tr>
        </thead>
        <tbody>
          {employees.map(e => (
            <tr key={e.id}>
              <td>{e.firstName} {e.lastName}</td><td>{e.email}</td><td>{e.department}</td>
              <td>{e.position}</td><td>{day(e.hireDate)}</td><td>{money(e.salary)}</td>
            </tr>
          ))}
        </tbody>
      </table></div>

      {lookups && <EmployeeForm lookups={lookups} onDone={() => { load(); refresh() }} />}

      <h2>{t.leaveRequests}</h2>
      <div className="table-wrap"><table>
        <thead>
          <tr><th>{t.employee}</th><th>{t.type}</th><th>{t.startDate}</th><th>{t.endDate}</th><th>{t.status}</th><th>{t.actions}</th></tr>
        </thead>
        <tbody>
          {leave.map(l => (
            <tr key={l.id}>
              <td>{l.employee}</td><td>{t.v[l.type] ?? l.type}</td><td>{day(l.startDate)}</td><td>{day(l.endDate)}</td><td>{t.v[l.status] ?? l.status}</td>
              <td className="row-actions">
                {l.status === 'Pending' && (
                  <>
                    <button className="ghost" disabled={busy !== ''} onClick={() => act(l.id, 'approve')}>{t.approve}</button>
                    <button className="ghost" disabled={busy !== ''} onClick={() => act(l.id, 'reject')}>{t.reject}</button>
                  </>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table></div>
      {lookups && <LeaveForm lookups={lookups} onDone={() => { load(); refresh() }} />}
    </section>
  )
}
