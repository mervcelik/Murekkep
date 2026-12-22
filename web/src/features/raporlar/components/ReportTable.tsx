import type { ReactNode } from 'react'
import Box from '@mui/material/Box'
import Card from '@mui/material/Card'
import CardActionArea from '@mui/material/CardActionArea'
import CardContent from '@mui/material/CardContent'
import LinearProgress from '@mui/material/LinearProgress'
import Paper from '@mui/material/Paper'
import Stack from '@mui/material/Stack'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableContainer from '@mui/material/TableContainer'
import TableFooter from '@mui/material/TableFooter'
import TableHead from '@mui/material/TableHead'
import TablePagination from '@mui/material/TablePagination'
import TableRow from '@mui/material/TableRow'
import Typography from '@mui/material/Typography'
import useMediaQuery from '@mui/material/useMediaQuery'
import { useTheme } from '@mui/material/styles'

export interface ReportColumn<T> {
  key: string
  header: string
  render: (row: T) => ReactNode
  align?: 'left' | 'right' | 'center'
  /** Kart görünümünde gösterilmez (başlık/alt satırda zaten var). */
  hideOnCard?: boolean
}

export interface ReportPagingProps {
  count: number
  page: number
  pageSize: number
  onPageChange: (page: number) => void
  onPageSizeChange: (size: number) => void
}

interface ReportTableProps<T> {
  label: string
  columns: ReportColumn<T>[]
  rows: T[] | undefined
  getKey: (row: T) => string
  loading?: boolean
  empty: string
  /** Toplam satırı: sütun anahtarına göre hücreler (yalnız masaüstü tabloda; kartta özet kartları yeterli). */
  totals?: Record<string, ReactNode>
  /** Kart başlığı ve alt satırı (xs). */
  cardTitle: (row: T) => ReactNode
  cardSubtitle?: (row: T) => ReactNode
  onRowClick?: (row: T) => void
  paging?: ReportPagingProps
}

/** Rapor tablosu: md ve üstünde tablo, küçük ekranda kart listesi (CLAUDE.md: tablolar kart listesine döner). */
export function ReportTable<T>({
  label,
  columns,
  rows,
  getKey,
  loading,
  empty,
  totals,
  cardTitle,
  cardSubtitle,
  onRowClick,
  paging,
}: ReportTableProps<T>) {
  const theme = useTheme()
  const isDesktop = useMediaQuery(theme.breakpoints.up('md'))

  return (
    <Paper variant="outlined">
      {loading && <LinearProgress />}
      {rows && rows.length === 0 && (
        <Box sx={{ p: 4, textAlign: 'center' }}>
          <Typography color="text.secondary">{empty}</Typography>
        </Box>
      )}
      {rows && rows.length > 0 && isDesktop && (
        <TableContainer>
          <Table size="small" aria-label={label}>
            <TableHead>
              <TableRow>
                {columns.map((c) => (
                  <TableCell key={c.key} align={c.align} sx={{ whiteSpace: 'nowrap' }}>
                    {c.header}
                  </TableCell>
                ))}
              </TableRow>
            </TableHead>
            <TableBody>
              {rows.map((row) => (
                <TableRow
                  key={getKey(row)}
                  hover={!!onRowClick}
                  onClick={onRowClick ? () => onRowClick(row) : undefined}
                  sx={onRowClick ? { cursor: 'pointer' } : undefined}
                >
                  {columns.map((c) => (
                    <TableCell
                      key={c.key}
                      align={c.align}
                      sx={c.align === 'right' ? { whiteSpace: 'nowrap' } : undefined}
                    >
                      {c.render(row)}
                    </TableCell>
                  ))}
                </TableRow>
              ))}
            </TableBody>
            {totals && (
              <TableFooter>
                <TableRow>
                  {columns.map((c, i) => (
                    <TableCell
                      key={c.key}
                      align={c.align}
                      sx={{
                        fontWeight: 700,
                        color: 'text.primary',
                        whiteSpace: 'nowrap',
                        fontSize: 'body2.fontSize',
                      }}
                    >
                      {totals[c.key] ?? (i === 0 ? 'Toplam' : '')}
                    </TableCell>
                  ))}
                </TableRow>
              </TableFooter>
            )}
          </Table>
        </TableContainer>
      )}
      {rows && rows.length > 0 && !isDesktop && (
        <Stack spacing={1} sx={{ p: 1 }} component="ul" aria-label={label}>
          {rows.map((row) => {
            const content = (
              <CardContent sx={{ py: 1.5 }}>
                <Typography sx={{ fontWeight: 600, wordBreak: 'break-word' }}>
                  {cardTitle(row)}
                </Typography>
                {cardSubtitle && (
                  <Typography variant="body2" color="text.secondary">
                    {cardSubtitle(row)}
                  </Typography>
                )}
                <Box
                  component="dl"
                  sx={{
                    display: 'grid',
                    gridTemplateColumns: 'auto 1fr',
                    columnGap: 2,
                    rowGap: 0.25,
                    m: 0,
                    mt: 1,
                  }}
                >
                  {columns
                    .filter((c) => !c.hideOnCard)
                    .map((c) => (
                      <Box key={c.key} sx={{ display: 'contents' }}>
                        <Typography component="dt" variant="body2" color="text.secondary">
                          {c.header}
                        </Typography>
                        <Typography
                          component="dd"
                          variant="body2"
                          sx={{ m: 0, textAlign: 'right' }}
                        >
                          {c.render(row)}
                        </Typography>
                      </Box>
                    ))}
                </Box>
              </CardContent>
            )
            return (
              <Card key={getKey(row)} variant="outlined" component="li" sx={{ listStyle: 'none' }}>
                {onRowClick ? (
                  <CardActionArea onClick={() => onRowClick(row)}>{content}</CardActionArea>
                ) : (
                  content
                )}
              </Card>
            )
          })}
        </Stack>
      )}
      {paging && paging.count > 0 && (
        <TablePagination
          component="div"
          count={paging.count}
          page={paging.page}
          onPageChange={(_, p) => paging.onPageChange(p)}
          rowsPerPage={paging.pageSize}
          onRowsPerPageChange={(e) => paging.onPageSizeChange(Number(e.target.value))}
          rowsPerPageOptions={[20, 50, 100]}
          labelRowsPerPage="Sayfa başına"
          labelDisplayedRows={({ from, to, count }) => `${from}–${to} / ${count}`}
        />
      )}
    </Paper>
  )
}
