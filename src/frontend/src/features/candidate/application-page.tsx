import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useParams, useSearchParams } from 'react-router'
import { PageHeader, SectionHeader } from '@/components/common/headers'
import { StatusBadge, Timeline } from '@/components/common/indicators'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { allCatalog, classSchema, getCampaign, subjectSchema } from '@/features/campaigns/contracts'
import { formatDate } from '@/lib/format'
import { ownApplication, ownHistory, ownProfile, ownReviews } from './api'
import type { Application } from './contracts'
import { applicationDeadline, canEdit } from './rules'
import { useCandidateSubject } from './shared'
import { ProfileForm } from './profile-page'
import { ApplicationFields, ExamFields } from './application-fields'
import { Documents } from './documents'
import { Preferences } from './preferences'
import { ApplicationSummary } from './application-summary'

const steps = ['Лични данни', 'Резултати', 'Документи', 'Желания', 'Преглед']
const labels: Record<string, string> = { Draft: 'Създадена чернова', Submitted: 'Заявлението е подадено', UnderReview: 'Преглед от комисията', ReturnedForCorrection: 'Върнато за корекция', Approved: 'Заявлението е одобрено' }
function ApplicationWorkspace({ app, edit }: { app: Application; edit: boolean }) {
  const subject = useCandidateSubject()
  const client = useQueryClient()
  const [params] = useSearchParams()
  const requestedStep = Number(params.get('step'))
  const step = Number.isInteger(requestedStep) ? Math.min(steps.length - 1, Math.max(0, requestedStep)) : 0
  const id = app.application.id
  const profile = useQuery(ownProfile(subject))
  const campaign = useQuery({ queryKey: ['catalog', String(app.application.campaignId)], queryFn: ({ signal }) => getCampaign(app.application.campaignId, signal), refetchInterval: 30_000 })
  const classes = useQuery({ queryKey: ['catalog', app.application.campaignId, 'all-classes'], queryFn: ({ signal }) => allCatalog('classes', classSchema, { campaignId: String(app.application.campaignId) }, signal), enabled: campaign.isSuccess })
  const subjects = useQuery({ queryKey: ['catalog', app.application.campaignId, 'all-subjects'], queryFn: ({ signal }) => allCatalog('subjects', subjectSchema, { campaignId: String(app.application.campaignId) }, signal), enabled: campaign.isSuccess })
  const reviews = useQuery(ownReviews(subject, id))
  const history = useQuery(ownHistory(subject, id))
  const stage = campaign.data?.stages.find(item => item.id === app.application.stageId)
  const editable = canEdit(app, stage)
  const deadline = applicationDeadline(app, stage)
  const base = '/candidate/applications/' + id
  const saved = (value: Application) => {
    client.setQueryData(ownApplication(subject, id).queryKey, value)
    void client.invalidateQueries({ predicate: query => query.queryKey[0] === 'private' && query.queryKey[1] === subject && query.queryKey[2] !== '/applications/' + id })
  }
  const editing = edit && editable
  return <>
    <PageHeader title={'Заявление № ' + app.application.registrationNumber} description={campaign.data?.name ?? 'Кампания № ' + app.application.campaignId}>
      <StatusBadge status={app.application.status} />
    </PageHeader>
    <div className="application-banner surface"><div><strong>{editing ? 'Продължете от последната запазена стъпка' : 'Данни за кандидатстването'}</strong>
      {deadline && <p>Краен срок: <time dateTime={deadline}>{formatDate(deadline)}</time> · София</p>}</div>
      {!edit && editable && <Button asChild><Link to={base + '/edit'}>Продължаване на заявлението</Link></Button>}
      <Button variant="outline" asChild><Link to="/candidate/applications">Всички заявления</Link></Button>
    </div>
    {campaign.isError && <p className="notice">Публичните условия на кампанията не са достъпни. Запазените данни и историята на заявлението остават видими.</p>}
    {edit && !editable && !campaign.isPending && <p className="notice">Заявлението не може да се редактира в текущия статус или период.</p>}
    {reviews.isError && <ErrorState error={reviews.error} retry={() => void reviews.refetch()} />}
    {reviews.data?.filter(item => item.comment).map(item => <aside className={'review-comment notice' + (item.decision === 'ReturnedForCorrection' ? ' warning' : '')} key={item.id}>
      <strong>Коментар от комисията · подадена версия {item.submissionRevision}</strong><p>{item.comment}</p>{item.completedUtc && <small>{formatDate(item.completedUtc)}</small>}
    </aside>)}
    {editing ? <>
      <nav className="wizard-nav" aria-label="Стъпки на заявлението"><ol className="steps">{steps.map((label, index) => <li key={label} aria-current={index === step ? 'step' : undefined}>
        <Link to={base + '/edit?step=' + index}><span>{index + 1}</span>{label}</Link>
      </li>)}</ol></nav>
      <div className="surface wizard-body" key={step}>
        {step === 0 && <>{profile.isError ? <ErrorState error={profile.error} retry={() => void profile.refetch()} /> : !profile.data ? <SkeletonLoader /> : <ProfileForm key={profile.data.rowVersion} profile={profile.data} />}
          <ApplicationFields key={app.application.rowVersion} app={app} saved={saved} /></>}
        {step === 1 && (subjects.isError || classes.isError ? <ErrorState error={subjects.error ?? classes.error} retry={() => { void subjects.refetch(); void classes.refetch() }} /> : !subjects.data || !classes.data ? <SkeletonLoader /> : <ExamFields key={app.application.rowVersion} app={app} subjects={subjects.data} classes={classes.data} saved={saved} />)}
        {step === 2 && <Documents app={app} editable saved={saved} />}
        {step === 3 && (classes.isError ? <ErrorState error={classes.error} retry={() => void classes.refetch()} /> : !classes.data ? <SkeletonLoader /> : <Preferences key={app.application.rowVersion} app={app} classes={classes.data} saved={saved} />)}
        {step === 4 && <ApplicationSummary app={app} profile={profile.data} editable saved={saved} />}
      </div>
      <div className="wizard-actions">{step > 0 && <Button variant="outline" asChild><Link to={base + '/edit?step=' + (step - 1)}>Предишна стъпка</Link></Button>}
        {step < 4 && <Button asChild><Link to={base + '/edit?step=' + (step + 1)}>Следваща стъпка</Link></Button>}</div>
    </> : <div className="surface"><ApplicationSummary app={app} profile={profile.data} editable={false} saved={saved} /><Documents app={app} editable={false} saved={saved} /></div>}
    <SectionHeader title="История на заявлението" />
    {history.isError ? <ErrorState error={history.error} retry={() => void history.refetch()} /> : !history.data ? <SkeletonLoader /> : <Timeline items={history.data.map((item, index) => ({ id: String(index), title: labels[item.toStatus] ?? 'Промяна на статуса', time: item.createdUtc, label: formatDate(item.createdUtc), detail: 'Версия на заявлението: ' + item.applicationRevision }))} />}
  </>
}
export function ApplicationPage({ edit = false }: { edit?: boolean }) {
  const { id = '' } = useParams()
  const subject = useCandidateSubject()
  const valid = /^[1-9]\d{0,9}$/.test(id) && Number(id) <= 2147483647
  const query = useQuery({ ...ownApplication(subject, Number(id)), enabled: valid, refetchOnWindowFocus: false })
  if (!valid) return <EmptyState title="Заявлението не е намерено" />
  if (query.isError) return <ErrorState error={query.error} retry={() => void query.refetch()} />
  if (!query.data) return <SkeletonLoader />
  return <ApplicationWorkspace key={id} app={query.data} edit={edit} />
}
