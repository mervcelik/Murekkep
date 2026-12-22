import { useEffect } from 'react'
import Box from '@mui/material/Box'
import Tab from '@mui/material/Tab'
import Tabs from '@mui/material/Tabs'
import { useSearchParams } from 'react-router'
import { PageHeader } from '@/shared/components/PageHeader'
import { MailLogList } from '../components/MailLogList'
import { MailSettingsForm } from '../components/MailSettingsForm'
import { MailTemplatesEditor } from '../components/MailTemplatesEditor'

const TABS = [
  { key: 'ayarlar', label: 'SMTP ayarları' },
  { key: 'sablonlar', label: 'Şablonlar ve imza' },
  { key: 'gecmis', label: 'Gönderim geçmişi' },
] as const

type TabKey = (typeof TABS)[number]['key']

/** Mail: SMTP ayarları, şablonlar ve gönderim geçmişi. Sekme adres çubuğunda (`?sekme=`). */
export default function MailPage() {
  const [params, setParams] = useSearchParams()
  const tab: TabKey = TABS.find((t) => t.key === params.get('sekme'))?.key ?? 'ayarlar'

  useEffect(() => {
    document.title = 'Mail — Mürekkep'
  }, [])

  return (
    <>
      <PageHeader
        title="Mail"
        subtitle="Fatura ve ekstreleri şirketinizin e-posta hesabından gönderin."
      />
      <Tabs
        value={tab}
        onChange={(_, v: TabKey) =>
          setParams(v === 'ayarlar' ? {} : { sekme: v }, { replace: true })
        }
        variant="scrollable"
        allowScrollButtonsMobile
        sx={{ mb: 2, borderBottom: 1, borderColor: 'divider' }}
      >
        {TABS.map((t) => (
          <Tab key={t.key} value={t.key} label={t.label} />
        ))}
      </Tabs>
      <Box role="tabpanel" aria-label={TABS.find((t) => t.key === tab)?.label}>
        {tab === 'ayarlar' && <MailSettingsForm />}
        {tab === 'sablonlar' && <MailTemplatesEditor />}
        {tab === 'gecmis' && <MailLogList />}
      </Box>
    </>
  )
}
