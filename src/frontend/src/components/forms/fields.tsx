import { useId, type ComponentProps, type ReactNode } from 'react'
import { Upload } from 'lucide-react'

export function FormField({ id, label, error, hint, children }: { id: string; label: string; error?: string; hint?: string; children: ReactNode }) {
  return <div className="field"><label htmlFor={id}>{label}</label>{children}
    {hint && <small id={id + '-hint'}>{hint}</small>}
    {error && <span className="field-error" id={id + '-error'} role="alert">{error}</span>}
  </div>
}
export function SelectField({ label, options, ...props }: ComponentProps<'select'> & { label: string; options: { value: string; label: string }[] }) {
  const generated = useId()
  const id = props.id ?? generated
  return <FormField id={id} label={label}><select {...props} id={id} className="control">{options.map(option => <option key={option.value} value={option.value}>{option.label}</option>)}</select></FormField>
}
export function DateTimePicker({ label, value, onChange, error }: { label: string; value: string; onChange: (wallTime: string) => void; error?: string }) {
  const id = useId()
  return <FormField id={id} label={label} hint="Местно време в София" error={error}>
    <input className="control" id={id} type="datetime-local" value={value} onChange={event => onChange(event.target.value)} aria-invalid={Boolean(error)} aria-describedby={id + '-hint' + (error ? ' ' + id + '-error' : '')} />
  </FormField>
}
export function FileUploader({ onFiles, accept, multiple = false, disabled }: { onFiles: (files: File[]) => void; accept?: string; multiple?: boolean; disabled?: boolean }) {
  const id = useId()
  return <FormField id={id} label="Изберете документ"><div className="upload-field"><Upload size={19} aria-hidden />
    <input id={id} type="file" accept={accept} multiple={multiple} disabled={disabled} onChange={event => {
      onFiles(Array.from(event.currentTarget.files ?? []))
      event.currentTarget.value = ''
    }} />
  </div></FormField>
}
