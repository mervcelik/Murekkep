import type { ReactNode } from 'react'
import Card from '@mui/material/Card'
import CardActionArea from '@mui/material/CardActionArea'
import CardContent from '@mui/material/CardContent'
import Skeleton from '@mui/material/Skeleton'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router'

interface SummaryCardProps {
  title: string
  /** Yüklenirken undefined: iskelet gösterilir. */
  value: string | undefined
  detail?: ReactNode
  hint: string
  to: string
  linkLabel: string
}

/** Ana ekran özet kartı; tıklanınca ilgili rapora gider (01-PROJE-TANIMI.md §3.2). */
export function SummaryCard({ title, value, detail, hint, to, linkLabel }: SummaryCardProps) {
  return (
    <Card variant="outlined" sx={{ height: '100%' }}>
      <CardActionArea component={RouterLink} to={to} aria-label={linkLabel} sx={{ height: '100%' }}>
        <CardContent>
          <Typography color="text.secondary" variant="body2">
            {title}
          </Typography>
          <Typography variant="h5" component="p" sx={{ my: 1, whiteSpace: 'nowrap' }}>
            {value ?? <Skeleton width="70%" aria-label="Yükleniyor" />}
          </Typography>
          {detail && value !== undefined && (
            <Typography variant="body2" component="p" sx={{ mb: 0.5 }}>
              {detail}
            </Typography>
          )}
          <Typography color="text.secondary" variant="caption">
            {hint}
          </Typography>
        </CardContent>
      </CardActionArea>
    </Card>
  )
}
