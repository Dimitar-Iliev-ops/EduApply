import { GraduationCap, Menu } from 'lucide-react'
import { Link, NavLink, Outlet } from 'react-router'
import { Button } from '@/components/ui/button'
import { useSession } from '@/hooks/use-session'
import { homeFor } from '@/features/auth/contracts'

export function Brand() {
  return <Link className="brand" to="/" aria-label="EduApply – начална страница"><span className="brand-mark"><GraduationCap size={22} aria-hidden /></span>EduApply</Link>
}
export function PublicLayout() {
  const account = useSession()
  const destination = account.kind === 'authenticated' ? homeFor(account.user) : '/login'
  return <>
    <a className="skip" href="#main">Към съдържанието</a>
    <header className="public-bar"><div className="container public-nav">
      <Brand />
      <nav className="public-links" aria-label="Основна навигация"><NavLink to="/" end>Начало</NavLink><NavLink to="/campaigns">Кампании</NavLink><NavLink to="/programs">Училища и програми</NavLink></nav>
      <Button asChild variant="outline"><Link to={destination}>{account.kind === 'authenticated' ? 'Моят портал' : 'Вход'}</Link></Button>
      <details className="public-mobile"><summary aria-label="Навигация"><Menu size={21} aria-hidden /></summary>
        <nav aria-label="Мобилна навигация"><Link to="/">Начало</Link><Link to="/campaigns">Кампании</Link><Link to="/programs">Училища и програми</Link></nav>
      </details>
    </div></header>
    <main id="main" tabIndex={-1}><Outlet /></main>
    <footer className="site-footer"><div className="container split"><span>EduApply</span><span>Платформа за училищен прием</span></div></footer>
  </>
}
export function AuthLayout() {
  return <div className="auth-page"><header className="auth-bar container"><Brand /><Link to="/campaigns">Към кампаниите</Link></header>
    <main className="auth-main" id="main"><Outlet /></main></div>
}
