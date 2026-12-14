import type { ReactNode } from 'react'
import { ChevronRight } from 'lucide-react'
import { Link } from 'react-router'

export function PageHeader({ title, description, children }: { title: string; description?: string; children?: ReactNode }) {
  return <header className="page-heading"><div><h1>{title}</h1>{description && <p className="muted">{description}</p>}</div>{children}</header>
}
export function SectionHeader({ title, description, children }: { title: string; description?: string; children?: ReactNode }) {
  return <header className="section-heading"><div><h2>{title}</h2>{description && <p className="muted">{description}</p>}</div>{children}</header>
}
export function Breadcrumbs({ trail }: { trail: { title: string; to?: string }[] }) {
  return <nav className="breadcrumbs" aria-label="Път до страницата"><ol>{trail.map((item, index) =>
    <li key={item.title}>{index > 0 && <ChevronRight size={14} aria-hidden />}{item.to ? <Link to={item.to}>{item.title}</Link> : <span aria-current="page">{item.title}</span>}</li>
  )}</ol></nav>
}
