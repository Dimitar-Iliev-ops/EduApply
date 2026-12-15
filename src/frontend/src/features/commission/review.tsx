import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Dialog } from 'radix-ui'
import { Link, useLocation, useParams } from 'react-router'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { PageHeader } from '@/components/common/headers'
import { StatusBadge } from '@/components/common/indicators'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { FormField } from '@/components/forms/fields'
import { formatDate, formatNumber } from '@/lib/format'
import { ApiError } from '@/services/gateway'
import { Calculation } from '@/features/candidate/shared'
import { decide, detailQuery, scoreQuery, type ReviewAction, type ReviewDetail } from './api'
import { ReviewDocuments } from './documents'
import { useReviewer } from './queue'

function AcademicEvidence({ data, subject }: { data: ReviewDetail; subject: string }) {
  const { application, submission } = data
  const scores = useQuery(scoreQuery(subject, application.id, submission.revision))
  return <>
    <h2>Изпити и оценки</h2>
    <dl className="result-list">{submission.payload.examResults.map(item => <div key={item.subjectId}><dt>{item.subjectCode}</dt><dd>{formatNumber(item.score)}</dd></div>)}</dl>
    <h2>Подредени желания</h2>
    {scores.isError && <ErrorState error={scores.error} retry={() => void scores.refetch()} />}
    {scores.isPending && <SkeletonLoader label="Зареждане на изчислените балове…" />}
    <ol className="commission-events">{submission.payload.preferences.toSorted((a, b) => a.position - b.position).map(item => {
      const current = data.classes.find(entry => entry.classId === item.classId)
      const score = scores.data?.classes.find(entry => entry.classId === item.classId)?.calculation
      return <li key={item.classId}>
        <strong>{item.position}. {item.className} · {item.classCode}</strong>
        <p>{current ? current.schoolName + ' · ' + current.programName : 'Няма данни за училището и програмата.'}</p>
        <small>Запазена версия на формулата: {item.formulaVersion}</small>
        {score && <details className="score-detail"><summary>Бал: {score.totalScore === null ? 'Няма изчислен бал' : formatNumber(score.totalScore)}</summary><Calculation calculation={score} /></details>}
      </li>
    })}</ol>
  </>
}

const events: Record<string, string> = {
  Draft: 'Създадена чернова', Submitted: 'Подадено заявление', UnderReview: 'Започнат преглед',
  Approved: 'Одобрено заявление', ReturnedForCorrection: 'Върнато за корекция',
}
function ReviewHistory({ data, subject }: { data: ReviewDetail; subject: string }) {
  return <>
    <h2>Хронология на заявлението</h2>
    <ol className="commission-events">{[...data.history].reverse().map(entry => <li key={entry.applicationRevision}>
      <strong>{entry.fromStatus === 'ReturnedForCorrection' && entry.toStatus === 'Submitted' ? 'Подадена корекция' : events[entry.toStatus] ?? 'Промяна на статуса'}</strong>
      <small>{formatDate(entry.createdUtc)} · {entry.actorId === subject ? 'Вие' : entry.actorId || 'Система'} · версия {entry.applicationRevision}</small>
    </li>)}</ol>
    <h2>Решения на комисията</h2>
    {data.reviews.length ? <ol className="commission-events">{[...data.reviews].reverse().map(item => <li key={item.id}>
      <StatusBadge status={item.decision ?? 'UnderReview'} /><strong> Подадена версия {item.submissionRevision}</strong>
      <small>{item.reviewerId === subject ? 'Вие' : item.reviewerId} · Начало {formatDate(item.startedUtc)}{item.completedUtc && ' · Решение ' + formatDate(item.completedUtc)}</small>
      {item.comment && <p className="review-text">{item.comment}</p>}
    </li>)}</ol> : <p className="muted">Все още няма прегледи.</p>}
  </>
}

function ReviewActions({ data, subject }: { data: ReviewDetail; subject: string }) {
  const client = useQueryClient()
  const [action, setAction] = useState<ReviewAction>()
  const [comment, setComment] = useState('')
  const [notice, setNotice] = useState('')
  const [invalid, setInvalid] = useState(false)
  const key = detailQuery(subject, data.application.id).queryKey
  const mutation = useMutation({
    mutationFn: (command: ReviewAction) => decide(data.application.id, command, data, comment.trim()),
    onSuccess: async (result, command) => {
      client.setQueryData(key, result)
      setAction(undefined)
      setComment('')
      setNotice('')
      toast.success(command === 'start-review' ? 'Прегледът е започнат.' : command === 'approve' ? 'Заявлението е одобрено.' : 'Заявлението е върнато за корекция.')
      await invalidate()
    },
    onError: async error => {
      if (!(error instanceof ApiError) || error.status !== 409) return
      setAction(undefined)
      setNotice('Заявлението или периодът за преглед е променен. Проверете обновения статус, преди да опитате отново.')
      await invalidate()
    },
  })
  function invalidate() {
    return client.invalidateQueries({ predicate: query => query.queryKey[0] === 'private' && query.queryKey[1] === subject &&
      typeof query.queryKey[2] === 'string' && query.queryKey[2].startsWith('/commission/') })
  }
  function open(command: ReviewAction) {
    mutation.reset()
    setNotice('')
    setComment('')
    setInvalid(false)
    setAction(command)
  }
  const returning = action === 'return'
  const allowed = returning ? data.canReturn : data.canApprove
  const active = data.reviews.find(item => item.submissionRevision === data.submission.revision && item.status === 'InProgress')
  return <section className="surface candidate-panel commission-action-panel">
    <h2>Действия по прегледа</h2>
    <StatusBadge status={data.application.status} />
    {active && <p>Рецензент: {active.reviewerId === subject ? 'Вие' : active.reviewerId}</p>}
    {notice && <p className="notice warning" role="alert">{notice}</p>}
    {!action && !notice && mutation.isError && <ErrorState error={mutation.error} />}
    {!data.canStartReview && !data.canApprove && !data.canReturn && <p className="muted">В момента нямате достъпно действие за тази версия.</p>}
    <div className="actions">
      {data.canStartReview && <Button disabled={mutation.isPending} onClick={() => { mutation.reset(); setNotice(''); mutation.mutate('start-review') }}>Започни преглед</Button>}
      {data.canApprove && <Button disabled={mutation.isPending} onClick={() => open('approve')}>Одобри</Button>}
      {data.canReturn && <Button disabled={mutation.isPending} variant="outline" onClick={() => open('return')}>Върни за корекция</Button>}
    </div>
    <Dialog.Root open={action === 'approve' || returning} onOpenChange={value => { if (!value && !mutation.isPending) setAction(undefined) }}>
      <Dialog.Portal><Dialog.Overlay className="overlay" /><Dialog.Content className="dialog surface">
        <Dialog.Title>{returning ? 'Връщане за корекция' : 'Потвърди одобрението'}</Dialog.Title>
        <Dialog.Description>{returning ? 'Кандидатът ще види коментара и може да подаде коригирана версия в срока.' : 'Одобрената версия може да участва в класирането.'}</Dialog.Description>
        <form className="form" onSubmit={event => {
          event.preventDefault()
          if (!allowed || mutation.isPending || !action) return
          if (returning && (comment.trim().length < 10 || (comment.match(/[\p{L}\p{N}]/gu)?.length ?? 0) < 3)) {
            setInvalid(true)
            document.getElementById('review-comment')?.focus()
            return
          }
          setInvalid(false)
          mutation.mutate(action)
        }}>
          <FormField id="review-comment" label={returning ? 'Коментар за корекция (задължителен)' : 'Коментар (по желание)'} error={invalid ? 'Въведете поне 10 знака, включително поне три букви или цифри.' : undefined}>
            <textarea className="control" id="review-comment" rows={4} maxLength={1000} value={comment} disabled={mutation.isPending}
              aria-invalid={invalid} aria-describedby={invalid ? 'review-comment-error' : undefined} onChange={event => setComment(event.target.value)} />
          </FormField>
          {mutation.isError && <ErrorState error={mutation.error} />}
          <div className="actions"><Dialog.Close asChild><Button disabled={mutation.isPending} variant="outline">Отказ</Button></Dialog.Close>
            <Button type="submit" disabled={mutation.isPending || !allowed}>{mutation.isPending ? 'Запазване…' : returning ? 'Изпрати за корекция' : 'Потвърди одобрението'}</Button></div>
        </form>
      </Dialog.Content></Dialog.Portal>
    </Dialog.Root>
  </section>
}

function Evidence({ data, subject }: { data: ReviewDetail; subject: string }) {
  const [tab, setTab] = useState<'candidate' | 'academic' | 'documents' | 'history'>('candidate')
  const payload = data.submission.payload
  const person = payload.personalInformation
  return <div className="commission-review-grid">
    <section className="surface candidate-panel">
      <nav className="commission-sections" aria-label="Раздели на заявлението">
        {([['candidate', 'Кандидат'], ['academic', 'Резултати и желания'], ['documents', 'Документи'], ['history', 'История']] as const).map(([id, label]) =>
          <Button key={id} variant={tab === id ? 'primary' : 'quiet'} aria-pressed={tab === id} onClick={() => setTab(id)}>{label}</Button>)}
      </nav>
      {tab === 'candidate' && <><h2>Данни от подадената версия</h2>
        <dl className="profile-identity">{[
          ['Име', person.firstName + ' ' + person.lastName], ['Имейл', person.email], ['Телефон', person.phoneNumber],
          ['Дата на раждане', person.dateOfBirth], ['Населено място', person.city], ['Адрес', person.addressLine], ['Предишно училище', payload.previousSchoolName],
        ].map(([label, value]) => <div key={label}><dt>{label}</dt><dd>{value || '—'}</dd></div>)}</dl>
        {payload.additionalInformation && <p className="review-text">{payload.additionalInformation}</p>}
      </>}
      {tab === 'academic' && <AcademicEvidence data={data} subject={subject} />}
      {tab === 'documents' && <ReviewDocuments key={data.submission.revision} id={data.application.id} revision={data.submission.revision} documents={payload.documents} />}
      {tab === 'history' && <ReviewHistory data={data} subject={subject} />}
    </section>
    <ReviewActions data={data} subject={subject} />
  </div>
}

export function CommissionReview() {
  const reviewer = useReviewer()
  const { id } = useParams()
  const location = useLocation()
  const number = Number(id)
  const valid = !!id && /^[1-9]\d{0,9}$/.test(id) && number <= 2147483647
  const query = useQuery({ ...detailQuery(reviewer?.id ?? '', number), enabled: !!reviewer && valid, staleTime: 0 })
  const back: unknown = location.state?.queue
  const queuePath = typeof back === 'string' && /^\/commission\/(applications|review)(\?|$)/.test(back) ? back : '/commission/applications'
  if (!valid) return <EmptyState title="Заявлението не е намерено" />
  if (query.isError) return <ErrorState error={query.error} retry={() => void query.refetch()} />
  if (!query.data || !reviewer) return <SkeletonLoader />
  const data = query.data
  return <>
    <PageHeader title={'Заявление № ' + data.application.registrationNumber} description={data.campaignName + ' · ' + data.stageName}>
      <Button asChild variant="outline"><Link to={queuePath}>Към списъка</Link></Button>
    </PageHeader>
    <p className="muted">Подадена версия {data.submission.revision} · {formatDate(data.submission.createdUtc)}</p>
    <Evidence key={data.application.id} data={data} subject={reviewer.id} />
  </>
}
