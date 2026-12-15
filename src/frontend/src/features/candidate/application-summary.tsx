import { useRef, useState } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import { AlertDialog } from 'radix-ui'
import { Link } from 'react-router'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { ErrorState, SkeletonLoader } from '@/components/common/states'
import { ownScores, ownValidation, submitApplication } from './api'
import { issueLabels, type Application, type CandidateProfile } from './contracts'
import { Calculation, useCandidateSubject } from './shared'
import { formatDate, formatNumber } from '@/lib/format'

export function ApplicationSummary({ app, profile, editable, saved }: { app: Application; profile?: CandidateProfile; editable: boolean; saved: (app: Application) => void }) {
  const subject = useCandidateSubject()
  const check = useQuery({ ...ownValidation(subject, app.application.id), refetchOnWindowFocus: false, refetchInterval: 10_000 })
  const scores = useQuery(ownScores(subject, app.application.id))
  const [confirm, setConfirm] = useState(false)
  const intent = useRef<{ version: string; id: string } | null>(null)
  const action = app.application.status === 'ReturnedForCorrection' ? 'resubmit' : 'submit'
  const submit = useMutation({ mutationFn: () => {
    if (intent.current?.version !== app.application.rowVersion) intent.current = { version: app.application.rowVersion, id: crypto.randomUUID() }
    return submitApplication(app.application.id, action, app.application.rowVersion, intent.current.id)
  }, onSuccess: data => { setConfirm(false); saved(data); toast.success('Заявлението е изпратено успешно. Регистрационен № ' + data.application.registrationNumber) } })
  const current = ['Draft', 'ReturnedForCorrection'].includes(app.application.status)
  const content = !current && app.lastSubmission ? app.lastSubmission.payload : app
  const person = !current && app.lastSubmission ? app.lastSubmission.payload.personalInformation : profile
  const ready = check.data?.rowVersion === app.application.rowVersion && (action === 'submit' ? check.data.canSubmitNow : check.data.canResubmitNow)
  return <section className="candidate-panel"><h2>Преглед на заявлението</h2>
    {person && <dl className="profile-identity"><div><dt>Кандидат</dt><dd>{person.firstName} {person.lastName}</dd></div><div><dt>Имейл</dt><dd>{person.email}</dd></div><div><dt>Дата на раждане</dt><dd>{person.dateOfBirth ?? 'Не е посочена'}</dd></div><div><dt>Адрес</dt><dd>{person.city}, {person.addressLine}</dd></div></dl>}
    <p><strong>Предишно училище:</strong> {content.previousSchoolName || 'Не е посочено'}</p>
    {content.additionalInformation && <p>{content.additionalInformation}</p>}
    <h3>Запазени резултати</h3><dl className="result-list">{content.examResults.map(item => <div key={item.subjectId}><dt>{item.subjectCode}</dt><dd>{formatNumber(item.score)}</dd></div>)}</dl>
    <h3>Желания по ред на предпочитание</h3><ol>{content.preferences.toSorted((a, b) => a.position - b.position).map(item => <li key={item.classId}>{item.className} · {item.classCode}</li>)}</ol>
    <p>Документи: {content.documents.length}</p>
    {app.lastSubmission && <p className="muted">Последно изпратена версия {app.lastSubmission.revision} · {formatDate(app.lastSubmission.createdUtc)}</p>}
    {!current && <p className="notice">Показани са данните от изпратената версия. Промени в профила не променят вече подаденото заявление.</p>}
    {scores.isError ? <ErrorState error={scores.error} retry={() => void scores.refetch()} /> : scores.data?.rowVersion === app.application.rowVersion && scores.data.classes.map(item => <details className="score-detail" key={item.classId}><summary>Бал за {item.className}</summary><Calculation calculation={item.calculation} /></details>)}
    {current && <><h3>Проверка преди изпращане</h3>{check.isError ? <ErrorState error={check.error} retry={() => void check.refetch()} /> : !check.data ? <SkeletonLoader label="Проверка на заявлението…" /> : <>
      {check.data.issues.length ? <ul className="validation-list">{check.data.issues.map((issue, index) => <li key={issue.code + index}>{issueLabels[issue.code] ?? 'Проверете данните в съответната стъпка.'}</li>)}</ul> : <p className="notice success">Всички задължителни данни са попълнени.</p>}
      <p className="muted">Изпращането е възможно само в разрешения период. След него данните се заключват за преглед от комисията.</p>
      {!profile?.dateOfBirth && <Link className="text-link" to="/candidate/profile">Попълване на профила</Link>}
      <Button variant="outline" disabled={check.isFetching} onClick={() => void check.refetch()}>Повторна проверка</Button>
    </>}
      {editable && <AlertDialog.Root open={confirm} onOpenChange={setConfirm}>
        <AlertDialog.Trigger asChild><Button disabled={!ready || submit.isPending}>{action === 'submit' ? 'Изпращане на заявлението' : 'Изпращане на корекцията'}</Button></AlertDialog.Trigger>
        <AlertDialog.Portal><AlertDialog.Overlay className="overlay" /><AlertDialog.Content className="dialog surface">
          <AlertDialog.Title>Потвърдете изпращането</AlertDialog.Title><AlertDialog.Description>Проверихте ли всички данни и подредбата на желанията? Изпратената версия се запазва и не може да се редактира, докато комисията не я върне за корекция.</AlertDialog.Description>
          {submit.isError && <ErrorState error={submit.error} />}
          <div className="actions"><AlertDialog.Cancel asChild><Button variant="outline" disabled={submit.isPending}>Назад</Button></AlertDialog.Cancel>
            <Button disabled={submit.isPending} onClick={() => submit.mutate()}>{submit.isPending ? 'Изпращане…' : 'Потвърждавам и изпращам'}</Button></div>
        </AlertDialog.Content></AlertDialog.Portal>
      </AlertDialog.Root>}
    </>}
  </section>
}
