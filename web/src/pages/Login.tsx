import { useState } from 'react'
import { Navigate } from 'react-router-dom'
import { useAuth } from '../auth'
import { useLang } from '../i18n/LangContext'
import { SESSION_EXPIRED_FLAG } from '../api'

export default function Login() {
  const { login, user } = useAuth()
  const { t, toggle, lang } = useLang()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [expired] = useState(() => {
    const flag = sessionStorage.getItem(SESSION_EXPIRED_FLAG)
    if (flag) sessionStorage.removeItem(SESSION_EXPIRED_FLAG)
    return flag === '1'
  })

  async function submit(e: React.FormEvent) {
    e.preventDefault()
    setBusy(true)
    setError('')
    try {
      await login(email, password)
    } catch {
      setError(t.loginError)
    } finally {
      setBusy(false)
    }
  }

  if (user) return <Navigate to="/" replace />

  return (
    <div className="login-wrap">
      <form className="login-card" onSubmit={submit}>
        <p className="eyebrow">{t.appSub}</p>
        <h1>{t.appName}</h1>
        <label>{t.email}
          <input type="email" value={email} onChange={e => setEmail(e.target.value)} required autoComplete="username" />
        </label>
        <label>{t.password}
          <input type="password" value={password} onChange={e => setPassword(e.target.value)} required autoComplete="current-password" />
        </label>
        {expired && <p className="empty-note" role="status">{t.sessionExpired}</p>}
        {error && <p className="error">{error}</p>}
        <button type="submit" disabled={busy}>{t.login}</button>
        <button type="button" className="lang-switch" onClick={toggle}>{lang === 'en' ? 'العربية' : 'English'}</button>
      </form>
    </div>
  )
}
