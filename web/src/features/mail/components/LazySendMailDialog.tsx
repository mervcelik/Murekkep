import { lazy, Suspense, type ComponentProps } from 'react'
import type { SendMailDialog as Dialog } from './SendMailDialog'

const SendMailDialog = lazy(() =>
  import('./SendMailDialog').then((m) => ({ default: m.SendMailDialog })),
)

/** Düzenleyici (TipTap) fatura/cari sayfasıyla değil, pencere ilk açıldığında yüklenir. */
export function LazySendMailDialog(props: ComponentProps<typeof Dialog>) {
  if (!props.open) return null
  return (
    <Suspense fallback={null}>
      <SendMailDialog {...props} />
    </Suspense>
  )
}
