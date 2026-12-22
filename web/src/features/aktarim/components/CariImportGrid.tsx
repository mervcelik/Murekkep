import Box from '@mui/material/Box'
import IconButton from '@mui/material/IconButton'
import Tooltip from '@mui/material/Tooltip'
import DeleteOutlined from '@mui/icons-material/DeleteOutlined'
import { alpha } from '@mui/material/styles'
import { DataGrid, type GridColDef, type GridRenderCellParams } from '@mui/x-data-grid'
import { trTR } from '@mui/x-data-grid/locales'
import { CARI_FIELDS } from '@/features/cariler'
import { COLUMN_LABELS, type CariField, type EditableCariRow, type RowErrors } from '../cariImport'

interface GridRow extends Record<CariField, string> {
  id: string
  rowNo: number
}

interface CariImportGridProps {
  rows: EditableCariRow[]
  errors: Map<string, RowErrors>
  onChange: (key: string, field: CariField, value: string) => void
  onDelete: (key: string) => void
}

const WIDTHS: Partial<Record<CariField, number>> = {
  title: 240,
  address: 240,
  note: 200,
  email: 200,
}

/** Düzenlenebilir aktarım tablosu (md ve üstü; MUI X DataGrid MIT). Hatalı hücre kırmızı, açıklama ipucunda. */
export function CariImportGrid({ rows, errors, onChange, onDelete }: CariImportGridProps) {
  const columns: GridColDef<GridRow>[] = [
    // Sil sütunu başta: tablo yatayda taşar, sağdaki sütunlar ekran dışında kalabilir.
    {
      field: 'actions',
      headerName: '',
      width: 60,
      sortable: false,
      editable: false,
      renderCell: (p) => (
        <IconButton
          aria-label={`${p.row.rowNo}. satırı sil`}
          size="small"
          onClick={() => onDelete(p.row.id)}
        >
          <DeleteOutlined fontSize="small" />
        </IconButton>
      ),
    },
    { field: 'rowNo', headerName: 'Satır', width: 70, editable: false, sortable: false },
    ...CARI_FIELDS.map((field): GridColDef<GridRow> => ({
      field,
      headerName: COLUMN_LABELS[field] + (field === 'title' || field === 'taxNumber' ? ' *' : ''),
      width: WIDTHS[field] ?? 140,
      editable: true,
      sortable: false,
      cellClassName: (p) => (errors.get(String(p.id))?.[field] ? 'hatali' : ''),
      renderCell: (p: GridRenderCellParams<GridRow, string>) => {
        const message = errors.get(String(p.id))?.[field]
        return message ? (
          <Tooltip title={message}>
            <Box component="span" sx={{ width: '100%', minHeight: '1em' }} aria-invalid="true">
              {p.value || '—'}
            </Box>
          </Tooltip>
        ) : (
          p.value
        )
      },
    })),
  ]

  const gridRows: GridRow[] = rows.map((r) => ({ id: r.key, rowNo: r.rowNo, ...r.values }))

  return (
    <Box
      sx={(t) => ({
        '& .hatali': {
          bgcolor: alpha(t.palette.error.main, 0.08),
          color: 'error.main',
          boxShadow: `inset 0 0 0 1px ${t.palette.error.main}`,
        },
      })}
    >
      <DataGrid
        aria-label="Aktarılacak cariler"
        rows={gridRows}
        columns={columns}
        density="compact"
        disableColumnMenu
        disableRowSelectionOnClick
        localeText={trTR.components.MuiDataGrid.defaultProps.localeText}
        initialState={{ pagination: { paginationModel: { pageSize: 50 } } }}
        pageSizeOptions={[50, 100]}
        processRowUpdate={(next, previous) => {
          for (const field of CARI_FIELDS)
            if (next[field] !== previous[field]) onChange(next.id, field, next[field] ?? '')
          return next
        }}
        sx={{ height: 560 }}
      />
    </Box>
  )
}
