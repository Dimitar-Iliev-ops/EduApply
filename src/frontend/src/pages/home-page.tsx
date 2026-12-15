import { useQuery } from '@tanstack/react-query'
import { campaignList, stageToStart } from '@/features/campaigns/contracts'
import { formatDate } from '@/lib/format'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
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
  const campaigns = useQuery({ queryKey: ['catalog', 'active'], queryFn: ({ signal }) => campaignList(signal) })
  const current = campaigns.data?.items.filter(item => stageToStart(item)).slice(0, 3) ?? []
  return <div className="container">
    <section className="hero">
      <div className="hero-copy"><h1>Училищен прием<br />на едно място</h1>
        <p>Разгледайте кампаниите и паралелките, подгответе заявлението си и проследете резултата от приема.</p>
        <div className="hero-actions"><Button asChild><Link to="/campaigns">Вижте кампаниите <ArrowRight size={18} aria-hidden /></Link></Button>
          <Button asChild variant="outline"><Link to="/register">Създайте профил</Link></Button></div>
      </div>
      <img className="hero-image" src={photo} alt="" width={1200} height={800} />
    </section>
    <section className="home-campaigns" aria-labelledby="current-campaigns">
      <div className="section-heading"><h2 id="current-campaigns">Прием и срокове</h2><Link to="/campaigns">Всички кампании</Link></div>
      {campaigns.isPending ? <SkeletonLoader /> : campaigns.isError ? <ErrorState error={campaigns.error} retry={() => void campaigns.refetch()} /> : current.length ?
        <div className="catalog-grid">{current.map(campaign => {
          const stage = stageToStart(campaign)!
          return <article className="surface campaign-card" key={campaign.id}><p className="muted">{campaign.schoolYear} · {stage.name}</p><h3>{campaign.name}</h3>
            <p>Краен срок <strong>{formatDate(stage.applicationsCloseUtc)}</strong></p><Button asChild variant="outline"><Link to={'/campaigns/' + campaign.id}>Вижте условията</Link></Button></article>
        })}</div> : <EmptyState title="Няма отворени или предстоящи кампании" description="Проверете отново за нови срокове за прием." />}
    </section>
    <section className="steps-section" aria-labelledby="process-title">
      <div className="section-heading"><h2 id="process-title">Как протича приемът</h2><ArrowDownRight aria-hidden size={24} /></div>
      <div className="process-grid">{steps.map(step => <article key={step.title} className="process-card surface">
        <span className="process-icon"><step.icon size={22} aria-hidden /></span><h3>{step.title}</h3><p className="muted">{step.description}</p>
      </article>)}</div>
    </section>
    <section className="faq-section" aria-labelledby="faq-title"><div className="section-heading"><h2 id="faq-title">Често задавани въпроси</h2><Link to="/programs">Училища и програми</Link></div>
      <details className="surface"><summary>Мога ли да подготвя заявлението предварително?</summary><p>Да, можете да запазите чернова. Подайте заявлението в обявения срок за вашия етап.</p></details>
      <details className="surface"><summary>Как се взема предвид подредбата на желанията?</summary><p>Първото желание е с най-висок приоритет. Класирането взема предвид желанията, бала за конкретната паралелка и местата.</p></details>
      <details className="surface"><summary>Къде да проверя резултата си?</summary><p>След публикуване ще видите собствения си резултат в кандидатския портал.</p></details>
    </section>
  </div>
}
