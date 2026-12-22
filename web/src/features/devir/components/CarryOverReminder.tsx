import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import Stack from '@mui/material/Stack'
import { Link as RouterLink } from 'react-router'
import { useGetCarryOverStatusQuery } from '../api'
import { devirPath } from '../constants'

/**
 * Devir hatırlatması (K-037) ve "güncel değil" uyarısı (K-065). Bu yılın devri yapılmamışsa ve önceki yılda hareket
 * varsa "Devir yap", önceki yıla kayıt girildiği için güncel olmayan devir varsa "Yeniden hesapla" önerir.
 * `year` verilirse o yılın durumu (ekstre ekranı); verilmezse bugünün yılı.
 */
export function CarryOverReminder({ year }: { year?: number } = {}) {
  const { data } = useGetCarryOverStatusQuery(year)
  if (!data || (!data.needsReminder && data.staleYears.length === 0)) return null
  const firstStale = data.staleYears[0]

  return (
    <Stack spacing={1} sx={{ mb: 3 }}>
      {data.needsReminder && (
        <Alert
          severity="warning"
          action={
            <Button color="inherit" size="small" component={RouterLink} to={devirPath(data.year)}>
              Devir yap
            </Button>
          }
        >
          {data.year} devri henüz yapılmadı. {data.year - 1} sonu bakiyeleri yeni yıla aktarılmadı.
        </Alert>
      )}
      {firstStale !== undefined && (
        <Alert
          severity="warning"
          action={
            <Button color="inherit" size="small" component={RouterLink} to={devirPath(firstStale)}>
              Yeniden hesapla
            </Button>
          }
        >
          {data.staleYears.join(', ')} devri güncel değil: devirden sonra önceki yıla kayıt girildi.
        </Alert>
      )}
    </Stack>
  )
}
