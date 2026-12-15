import { useState, type ComponentProps } from 'react'
import { Eye, EyeOff } from 'lucide-react'
import { Button } from '@/components/ui/button'

export function PasswordField(props: ComponentProps<'input'>) {
  const [visible, setVisible] = useState(false)
  const Icon = visible ? EyeOff : Eye
  return <div className="password-field">
    <input {...props} className="control" type={visible ? 'text' : 'password'} />
    <Button variant="quiet" aria-label={visible ? 'Скриване на паролата' : 'Показване на паролата'} aria-pressed={visible} onClick={() => setVisible(value => !value)}><Icon aria-hidden size={18} /></Button>
  </div>
}
