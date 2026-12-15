import { ArrowDownRight, ArrowRight, GraduationCap, ListChecks, School } from 'lucide-react'
import { Link } from 'react-router'
import { Button } from '@/components/ui/button'
import photo from '@/assets/school-courtyard.webp'

const steps = [
  { icon: School, title: 'Изберете кампания', description: 'Вижте училищата, паралелките и сроковете за прием.' },
  { icon: ListChecks, title: 'Подредете желанията', description: 'Посочете предпочитаните паралелки във вашето заявление.' },
  { icon: GraduationCap, title: 'Проверете резултата', description: 'Влезте в профила си, за да видите публикуваното си класиране.' },
]
export function HomePage() {
  return <div className="container">
    <section className="hero">
      <div className="hero-copy"><h1>Училищен прием<br />на едно място</h1>
        <p>Разгледайте кампаниите и паралелките, подгответе заявлението си и проследете резултата от приема.</p>
        <div className="hero-actions"><Button asChild><Link to="/campaigns">Вижте кампаниите <ArrowRight size={18} aria-hidden /></Link></Button>
          <Button asChild variant="outline"><Link to="/register">Създайте профил</Link></Button></div>
      </div>
      <img className="hero-image" src={photo} alt="" width={1200} height={800} />
    </section>
    <section className="steps-section" aria-labelledby="process-title">
      <div className="section-heading"><h2 id="process-title">Как протича приемът</h2><ArrowDownRight aria-hidden size={24} /></div>
      <div className="process-grid">{steps.map(step => <article key={step.title} className="process-card surface">
        <span className="process-icon"><step.icon size={22} aria-hidden /></span><h3>{step.title}</h3><p className="muted">{step.description}</p>
      </article>)}</div>
    </section>
  </div>
}
