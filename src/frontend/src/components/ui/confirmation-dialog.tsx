import type { ReactElement } from 'react'
import { AlertDialog } from 'radix-ui'
import { Button } from './button'

export function ConfirmationDialog({ trigger, title, description, confirm, onConfirm }: {
  trigger: ReactElement; title: string; description: string; confirm: string; onConfirm: () => void
}) {
  return <AlertDialog.Root>
    <AlertDialog.Trigger asChild>{trigger}</AlertDialog.Trigger>
    <AlertDialog.Portal>
      <AlertDialog.Overlay className="overlay" />
      <AlertDialog.Content className="dialog surface">
        <AlertDialog.Title>{title}</AlertDialog.Title>
        <AlertDialog.Description className="muted">{description}</AlertDialog.Description>
        <div className="actions"><AlertDialog.Cancel asChild><Button variant="outline">Отказ</Button></AlertDialog.Cancel>
          <AlertDialog.Action asChild><Button onClick={onConfirm}>{confirm}</Button></AlertDialog.Action></div>
      </AlertDialog.Content>
    </AlertDialog.Portal>
  </AlertDialog.Root>
}
