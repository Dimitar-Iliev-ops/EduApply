import { useState } from 'react'
import { BookOpen, Building2, CalendarDays, Calculator, ChartColumn, GraduationCap as ProgramIcon, Layers, ListChecks, Trophy, Users, ClipboardCheck, History, FileText, UserRound, GraduationCap, ArrowLeft, ChevronDown, LayoutDashboard, LogOut, Menu, PanelLeftClose, PanelLeftOpen, X } from 'lucide-react'
import { Dialog, DropdownMenu } from 'radix-ui'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router'
import { useMutation } from '@tanstack/react-query'
import { toast } from 'sonner'
import { Brand } from './public-layout'
import { Button } from '@/components/ui/button'
import { Breadcrumbs } from '@/components/common/headers'
import { homeFor, roleLabels, type Role, type User } from '@/features/auth/contracts'
import { session } from '@/features/auth/session'
import { errorMessage } from '@/services/gateway'
import { useSession } from '@/hooks/use-session'

const names: Record<Role, string> = { Candidate: 'Кандидатски портал', CommissionMember: 'Работно пространство на комисията', Administrator: 'Администраторски портал' }
const adminSections = [
  ['Прием', [
    ['campaigns', 'Кампании', CalendarDays], ['stages', 'Етапи', Layers], ['schools', 'Училища', Building2],
    ['programs', 'Специалности', ProgramIcon], ['classes', 'Паралелки', ListChecks], ['subjects', 'Учебни предмети', BookOpen], ['formulas', 'Формули за бал', Calculator],
  ]],
  ['Управление', [['applications', 'Заявления', FileText], ['users', 'Потребители', Users], ['commissions', 'Комисии', ClipboardCheck]]],
  ['Класиране', [['rankings', 'Класиране', Trophy], ['rankings/results', 'Резултати', ChartColumn], ['rankings/history', 'История на класиранията', History]]],
  ['Система', [['audit', 'Одитен журнал', BookOpen], ['profile', 'Профил', UserRound]]],
] as const

export function Sidebar({ role, onNavigate, collapsed = false }: { role: Role; onNavigate?: () => void; collapsed?: boolean }) {
  const path = { Candidate: '/candidate', CommissionMember: '/commission', Administrator: '/admin' }[role]
  return <nav className="sidebar-nav" aria-label={names[role]}>
    <NavLink end to={path} onClick={onNavigate} title={collapsed ? 'Табло' : undefined}><LayoutDashboard aria-hidden size={19} /><span>Табло</span></NavLink>
    {role === 'Candidate' && <><NavLink to="/candidate/applications" onClick={onNavigate} title={collapsed ? 'Заявления' : undefined}><FileText size={19} aria-hidden /><span>Заявления</span></NavLink><NavLink to="/candidate/results" onClick={onNavigate} title={collapsed ? 'Резултати' : undefined}><GraduationCap size={19} aria-hidden /><span>Резултати</span></NavLink><NavLink to="/candidate/profile" onClick={onNavigate} title={collapsed ? 'Моят профил' : undefined}><UserRound size={19} aria-hidden /><span>Моят профил</span></NavLink></>}
    {role === 'CommissionMember' && ([
      ['applications', 'Заявления', FileText], ['review', 'Преглед на заявления', ClipboardCheck],
      ['history', 'История на прегледите', History], ['profile', 'Профил', UserRound],
    ] as const).map(([route, label, Icon]) => <NavLink key={route} to={'/commission/' + route} onClick={onNavigate} title={collapsed ? label : undefined}><Icon size={19} aria-hidden /><span>{label}</span></NavLink>)}
    {role === 'Administrator' && adminSections.map(([title, links]) => <div className="admin-nav-group" key={title}>
      {!collapsed && <span className="admin-nav-label">{title}</span>}
      {links.map(([route, label, Icon]) => <NavLink key={route} end={route === 'rankings'} to={'/admin/' + route} onClick={onNavigate} title={collapsed ? label : undefined}>
        <Icon size={18} aria-hidden /><span>{label}</span>
      </NavLink>)}
    </div>)}
    <Link to="/campaigns" onClick={onNavigate} title={collapsed ? 'Към кампаниите' : undefined}><ArrowLeft aria-hidden size={19} /><span>Към кампаниите</span></Link>
  </nav>
}
export function Topbar({ user, role, collapsed, onCollapse }: { user: User; role: Role; collapsed: boolean; onCollapse: () => void }) {
  const [drawer, setDrawer] = useState(false)
  const navigate = useNavigate()
  const logout = useMutation({ mutationFn: session.logout, onSuccess: () => { navigate('/login', { replace: true }); toast.success('Излязохте от профила си.') }, onError: error => toast.error(errorMessage(error)) })
  return <header className="topbar">
    <Button className="desktop-toggle" variant="quiet" aria-label={collapsed ? 'Разгъване на навигацията' : 'Свиване на навигацията'} aria-expanded={!collapsed} onClick={onCollapse}>
      {collapsed ? <PanelLeftOpen size={20} aria-hidden /> : <PanelLeftClose size={20} aria-hidden />}
    </Button>
    <Dialog.Root open={drawer} onOpenChange={setDrawer}>
      <Dialog.Trigger asChild><Button className="mobile-toggle" variant="quiet" aria-label="Отваряне на навигацията"><Menu size={22} aria-hidden /></Button></Dialog.Trigger>
      <Dialog.Portal><Dialog.Overlay className="overlay" /><Dialog.Content className="drawer surface">
        <div className="split"><Dialog.Title>Навигация</Dialog.Title><Dialog.Close asChild><Button variant="quiet" aria-label="Затваряне"><X size={20} aria-hidden /></Button></Dialog.Close></div>
        <Dialog.Description className="sr-only">{names[role]}</Dialog.Description>
        <Sidebar role={role} onNavigate={() => setDrawer(false)} />
      </Dialog.Content></Dialog.Portal>
    </Dialog.Root>
    <span className="workspace-title">{names[role]}</span>
    <DropdownMenu.Root>
      <DropdownMenu.Trigger asChild><Button variant="quiet" className="account-trigger" aria-label="Меню на профила"><span className="avatar">{user.firstName.slice(0, 1)}{user.lastName.slice(0, 1)}</span><ChevronDown size={16} aria-hidden /></Button></DropdownMenu.Trigger>
      <DropdownMenu.Portal><DropdownMenu.Content className="profile-menu surface" align="end" sideOffset={8}>
        <DropdownMenu.Label><strong>{user.firstName} {user.lastName}</strong><small>{roleLabels[role]}</small></DropdownMenu.Label>
        <DropdownMenu.Separator className="menu-separator" />
        <DropdownMenu.Item disabled={logout.isPending} onSelect={() => logout.mutate()}><LogOut size={17} aria-hidden />Изход</DropdownMenu.Item>
      </DropdownMenu.Content></DropdownMenu.Portal>
    </DropdownMenu.Root>
  </header>
}
export function AppShell({ role }: { role: Role }) {
  const [collapsed, setCollapsed] = useState(false)
  const account = useSession()
  const location = useLocation()
  if (account.kind !== 'authenticated') return null
  return <div className={'shell' + (collapsed ? ' shell-collapsed' : '')}>
    <a className="skip" href="#main">Към съдържанието</a>
    <aside className="desktop-sidebar"><Brand /><Sidebar role={role} collapsed={collapsed} /></aside>
    <div className="shell-body"><Topbar key={location.pathname} user={account.user} role={role} collapsed={collapsed} onCollapse={() => setCollapsed(value => !value)} />
      <main className="workspace" id="main" tabIndex={-1}><Breadcrumbs trail={[{ title: 'Начало', to: '/' }, { title: 'Табло', to: location.pathname === homeFor(account.user) ? undefined : homeFor(account.user) }]} /><Outlet /></main>
    </div>
  </div>
}
