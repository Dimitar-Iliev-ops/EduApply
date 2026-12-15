import { type ComponentProps } from 'react'
import { Slot } from 'radix-ui'
import { cva, type VariantProps } from 'class-variance-authority'
import { cn } from '@/lib/cn'

const variants = cva('button', {
  variants: { variant: { primary: 'button-primary', outline: 'button-outline', quiet: 'button-quiet', danger: 'button-danger' } },
  defaultVariants: { variant: 'primary' },
})

export function Button({ asChild, variant, className, type, ...props }: ComponentProps<'button'> & VariantProps<typeof variants> & { asChild?: boolean }) {
  const Component = asChild ? Slot.Root : 'button'
  return <Component {...props} type={asChild ? undefined : type ?? 'button'} className={cn(variants({ variant }), className)} />
}
