import { useEffect, useState } from 'react'
import { AlertDialog } from 'radix-ui'
import { useNavigate } from 'react-router'
import { useSession } from '@/hooks/use-session'
import { Button } from '@/components/ui/button'
import { ScoreBreakdown } from '@/components/common/indicators'
import type { ClassScores } from './contracts'

export function useCandidateSubject() {
  const account = useSession()
  return account.kind === 'authenticated' ? account.user.id : ''
}
export function UnsavedChanges({ dirty }: { dirty: boolean }) {
  const [target, setTarget] = useState<string | null>(null)
  const navigate = useNavigate()
  useEffect(() => {
    if (!dirty) return
    const unload = (event: BeforeUnloadEvent) => { event.preventDefault() }
    const click = (event: MouseEvent) => {
      const anchor = (event.target as Element).closest?.('a[href]') as HTMLAnchorElement | null
      if (!anchor || event.defaultPrevented || event.button || event.ctrlKey || event.metaKey || event.shiftKey || anchor.target === '_blank') return
      if (anchor.href === window.location.href || anchor.getAttribute('href')?.startsWith('#')) return
      event.preventDefault()
      event.stopPropagation()
      setTarget(anchor.href)
    }
    window.addEventListener('beforeunload', unload)
    document.addEventListener('click', click, true)
    return () => { window.removeEventListener('beforeunload', unload); document.removeEventListener('click', click, true) }
  }, [dirty])
  return <AlertDialog.Root open={target !== null} onOpenChange={open => { if (!open) setTarget(null) }}>
    <AlertDialog.Portal><AlertDialog.Overlay className="overlay" /><AlertDialog.Content className="dialog surface">
      <AlertDialog.Title>Незапазени промени</AlertDialog.Title><AlertDialog.Description>Промените в тази стъпка ще бъдат загубени. Искате ли да продължите?</AlertDialog.Description>
      <div className="actions"><AlertDialog.Cancel asChild><Button variant="outline">Оставам тук</Button></AlertDialog.Cancel>
        <AlertDialog.Action asChild><Button onClick={() => {
          if (!target) return
          const url = new URL(target)
          if (url.origin === window.location.origin) navigate(url.pathname + url.search + url.hash)
          else window.location.assign(target)
        }}>Напускане</Button></AlertDialog.Action></div>
    </AlertDialog.Content></AlertDialog.Portal>
  </AlertDialog.Root>
}
export function Calculation({ calculation }: { calculation: ClassScores[number]['calculation'] }) {
  return <div className="calculation"><p className="muted">{calculation.humanReadableFormula} · версия {calculation.formulaVersion}</p>
    <ScoreBreakdown total={calculation.totalScore} rows={calculation.components.map(item => ({ label: item.subjectCode, coefficient: item.coefficient, contribution: item.contribution }))} />
    {!calculation.isValid && <p className="field-error">Балът не може да бъде изчислен. Проверете задължителните резултати.</p>}
    {calculation.isValid && !calculation.isEligible && <p className="field-error">Минималните условия за тази паралелка не са изпълнени.</p>}
  </div>
}
