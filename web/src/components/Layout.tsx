import { NavLink, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '../auth'
import { useLang } from '../i18n/LangContext'

export default function Layout() {
  const { user, logout } = useAuth()
  const { t, toggle, lang } = useLang()
  const { pathname } = useLocation()
  const title = pathname.startsWith('/hr') ? t.hr : pathname.startsWith('/inventory') ? t.inventory : pathname.startsWith('/finance') ? t.finance : t.dashboard
  return (
    <div className="shell">
      <aside>
        <div className="brand">
          <strong>{t.appName}</strong>
          <small>{t.appSub}</small>
        </div>
        <nav>
          <NavLink to="/" end>{t.dashboard}</NavLink>
          <NavLink to="/hr">{t.hr}</NavLink>
          <NavLink to="/inventory">{t.inventory}</NavLink>
          <NavLink to="/finance">{t.finance}</NavLink>
        </nav>
        <div className="side-foot">
          <button className="lang-switch" onClick={toggle}>{lang === 'en' ? 'العربية' : 'English'}</button>
          <span className="who">{user?.fullName} · {user?.role}</span>
          <button className="ghost" onClick={logout}>{t.logout}</button>
        </div>
      </aside>
      <main><h1 className="page-title">{title}</h1><Outlet /></main>
    </div>
  )
}
