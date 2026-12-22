import type { ReactNode } from 'react'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Grid from '@mui/material/Grid'
import Typography from '@mui/material/Typography'

export interface SummaryItem {
  label: string
  value: ReactNode
  hint?: ReactNode
  tone?: 'default' | 'success' | 'error'
}

/** Rapor özet kartları: xs'de iki sütun, md'den itibaren tek satır. */
export function SummaryCards({ items, label }: { items: SummaryItem[]; label: string }) {
  return (
    <Grid container spacing={2} sx={{ mb: 2 }} component="section" aria-label={label}>
      {items.map((item) => (
        <Grid key={item.label} size={{ xs: 6, md: 12 / Math.min(items.length, 4) }}>
          <Card variant="outlined" sx={{ height: '100%' }}>
            <CardContent sx={{ py: 1.5, '&:last-child': { pb: 1.5 } }}>
              <Typography color="text.secondary" variant="body2">
                {item.label}
              </Typography>
              <Typography
                variant="h6"
                component="p"
                sx={{
                  whiteSpace: 'nowrap',
                  overflow: 'hidden',
                  textOverflow: 'ellipsis',
                  color:
                    item.tone === 'success'
                      ? 'success.main'
                      : item.tone === 'error'
                        ? 'error.main'
                        : undefined,
                }}
              >
                {item.value}
              </Typography>
              {item.hint && (
                <Typography color="text.secondary" variant="caption" component="p">
                  {item.hint}
                </Typography>
              )}
            </CardContent>
          </Card>
        </Grid>
      ))}
    </Grid>
  )
}
