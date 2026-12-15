import { useEffect, useState } from 'react'
import { useMutation } from '@tanstack/react-query'
import { Dialog } from 'radix-ui'
import { FileText, Upload, X } from 'lucide-react'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { ConfirmationDialog } from '@/components/ui/confirmation-dialog'
import { ErrorState, SkeletonLoader } from '@/components/common/states'
import { FormField } from '@/components/forms/fields'
import { getDocument, removeDocument, uploadDocument } from './api'
import { UnsavedChanges } from './shared'
import { categories, categoryLabels, type Application, type CandidateDocument } from './contracts'

export function validateDocument(file: Pick<File, 'size' | 'type'>): string | null {
  if (!file.size || file.size > 5 * 1024 * 1024) return 'Файлът трябва да е до 5 MiB и да не е празен.'
  if (!['application/pdf', 'image/png', 'image/jpeg'].includes(file.type)) return 'Изберете PDF, PNG или JPEG.'
  return null
}
function DocumentPreview({ appId, document, close }: { appId: number; document: CandidateDocument; close: () => void }) {
  const [preview, setPreview] = useState<{ url: string; type: string } | null>(null)
  const [error, setError] = useState<unknown>(null)
  useEffect(() => {
    const controller = new AbortController()
    let url: string | undefined
    void getDocument(appId, document.id, controller.signal).then(blob => {
      if (controller.signal.aborted) return
      url = URL.createObjectURL(blob)
      setPreview({ url, type: blob.type })
    }).catch(reason => { if (!controller.signal.aborted) setError(reason) })
    return () => { controller.abort(); if (url) URL.revokeObjectURL(url) }
  }, [appId, document.id])
  return <Dialog.Root open onOpenChange={open => { if (!open) close() }}><Dialog.Portal><Dialog.Overlay className="overlay" /><Dialog.Content className="dialog surface document-preview">
    <div className="split"><Dialog.Title>{document.fileName}</Dialog.Title><Dialog.Close asChild><Button variant="quiet" aria-label="Затваряне на документа"><X aria-hidden /></Button></Dialog.Close></div>
    <Dialog.Description className="muted">Личен документ. Достъпът се проверява за всяко отваряне.</Dialog.Description>
    {error ? <ErrorState error={error} /> : !preview ? <SkeletonLoader label="Зареждане на документа…" />
      : <><a className="text-link" href={preview.url} download={document.fileName}>Изтегляне на документа</a>
        {preview.type === 'application/pdf' ? <iframe title={document.fileName} src={preview.url} sandbox="" /> : <img src={preview.url} alt={'Преглед на ' + document.fileName} />}</>}
  </Dialog.Content></Dialog.Portal></Dialog.Root>
}
export function Documents({ app, editable, saved }: { app: Application; editable: boolean; saved: (app: Application) => void }) {
  const [category, setCategory] = useState<(typeof categories)[number]>('EducationCertificate')
  const [file, setFile] = useState<File | null>(null)
  const [invalid, setInvalid] = useState<string | null>(null)
  const [preview, setPreview] = useState<CandidateDocument | null>(null)
  const upload = useMutation({ mutationFn: async () => {
    if (!file) throw new Error('Missing document')
    const body = new FormData()
    body.set('file', file); body.set('category', category); body.set('rowVersion', app.application.rowVersion)
    return uploadDocument(app.application.id, body)
  }, onSuccess: data => { saved(data); setFile(null); toast.success('Документът е качен.') } })
  const remove = useMutation({ mutationFn: (id: string) => removeDocument(app.application.id, id, app.application.rowVersion),
    onSuccess: data => { saved(data); toast.success('Документът е премахнат.') } })
  const busy = upload.isPending || remove.isPending
  const choose = (next?: File) => {
    if (!next) return
    const issue = validateDocument(next)
    setInvalid(issue)
    setFile(issue ? null : next)
  }
  return <section className="candidate-panel"><UnsavedChanges dirty={file !== null} /><h2>Документи</h2><p className="muted">Необходим е един документ за завършено образование. До 10 документа, всеки до 5 MiB. PDF, PNG или JPEG.</p>
    {editable && <div className="document-drop" onDragOver={event => event.preventDefault()} onDrop={event => { event.preventDefault(); if (!busy) choose(event.dataTransfer.files[0]) }}>
      <Upload aria-hidden /><p>Плъзнете файл тук или го изберете от устройството</p>
      <FormField id="document-file" label="Изберете документ"><input id="document-file" type="file" accept=".pdf,.png,.jpg,.jpeg" disabled={busy || app.documents.length >= 10} onChange={event => { choose(event.target.files?.[0]); event.target.value = '' }} /></FormField>
      <FormField id="document-category" label="Вид на документа"><select id="document-category" className="control" disabled={busy} value={category} onChange={event => setCategory(event.target.value as typeof category)}>{categories.map(value => <option value={value} key={value}>{categoryLabels[value]}</option>)}</select></FormField>
      {file && <p role="status">{file.name} · {(file.size / 1024).toFixed(0)} KiB</p>}
      {invalid && <p className="field-error" role="alert">{invalid}</p>}
      <Button disabled={!file || busy || app.documents.length >= 10} onClick={() => upload.mutate()}>{upload.isPending ? 'Качване…' : 'Качване на документа'}</Button>
      {upload.isPending && <progress aria-label="Качване на документа" />}
    </div>}
    {(upload.isError || remove.isError) && <ErrorState error={upload.error ?? remove.error} />}
    <ul className="document-list">{app.documents.map(item => <li className="surface" key={item.id}>
      <FileText aria-hidden /><div><strong>{item.fileName}</strong><small>{categoryLabels[item.category]} · {(item.length / 1024).toFixed(0)} KiB</small></div>
      <Button variant="outline" onClick={() => setPreview(item)}>Преглед</Button>
      {editable && <ConfirmationDialog trigger={<Button variant="quiet" disabled={busy} aria-label={'Премахване на ' + item.fileName}>Премахване</Button>} title="Премахване на документ" description="Ще трябва да качите документа отново, ако е необходим за кандидатстването." confirm="Премахване" onConfirm={() => remove.mutate(item.id)} />}
    </li>)}</ul>
    {!app.documents.length && <p className="muted">Все още няма качени документи.</p>}
    {preview && <DocumentPreview appId={app.application.id} document={preview} close={() => setPreview(null)} />}
  </section>
}
