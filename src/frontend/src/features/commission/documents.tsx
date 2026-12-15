import { useEffect, useState } from 'react'
import { Button } from '@/components/ui/button'
import { EmptyState, ErrorState, SkeletonLoader } from '@/components/common/states'
import { protectedDocument } from '@/features/auth/session'
import { categoryLabels, type CandidateDocument } from '@/features/candidate/contracts'
import { commissionPath } from './api'

function Preview({ path, name }: { path: string; name: string }) {
  const [file, setFile] = useState<{ url: string; type: string }>()
  const [error, setError] = useState<unknown>()
  const [attempt, retry] = useState(0)
  useEffect(() => {
    const controller = new AbortController()
    let url: string | undefined
    void protectedDocument(path, { signal: controller.signal }).then(blob => {
      if (controller.signal.aborted) return
      url = URL.createObjectURL(blob)
      setFile({ url, type: blob.type })
    }).catch((reason: unknown) => { if (!controller.signal.aborted) setError(reason) })
    return () => { controller.abort(); if (url) URL.revokeObjectURL(url) }
  }, [path, attempt])
  if (error) return <ErrorState error={error} retry={() => { setError(undefined); retry(value => value + 1) }} />
  if (!file) return <SkeletonLoader label="Зареждане на защитения документ…" />
  return <div className="commission-preview">
    <Button asChild variant="outline"><a href={file.url} download={name}>Изтегли документа</a></Button>
    {file.type === 'application/pdf' ? <iframe title={name} src={file.url} sandbox="" /> : <img src={file.url} alt={name} />}
  </div>
}

export function ReviewDocuments({ id, revision, documents }: { id: number; revision: number; documents: CandidateDocument[] }) {
  const [selected, setSelected] = useState(documents[0]?.id)
  const item = documents.find(document => document.id === selected)
  if (!documents.length) return <EmptyState title="Към тази версия няма документи" />
  const supported = item && ['application/pdf', 'image/jpeg', 'image/png'].includes(item.contentType)
  return <div className="commission-documents">
    <ul className="commission-file-list">{documents.map(document => <li key={document.id}>
      <Button variant={selected === document.id ? 'primary' : 'outline'} aria-pressed={selected === document.id} onClick={() => setSelected(document.id)}>{document.fileName}</Button>
      <small>{categoryLabels[document.category]}</small>
    </li>)}</ul>
    <div>{item && (supported ? <Preview key={item.id} name={item.fileName} path={commissionPath(id) + '/documents/' + item.id + '?preview=true&submissionRevision=' + revision} /> :
      <p className="notice warning">Форматът на документа не се поддържа за преглед.</p>)}</div>
  </div>
}
