import { createTheme } from '@mui/material/styles'
import { trTR as coreTrTR } from '@mui/material/locale'
import { trTR as pickersTrTR } from '@mui/x-date-pickers/locales'

/**
 * Mürekkep teması — renkler logodan (K-042, 02-MIMARI.md §12.1).
 * Görünüm resmi ve sade; tema ayarları sadece bu dosyada yapılır.
 */
export const brandColors = {
  primary: '#021033',
  secondary: '#0B47A8',
  background: '#F5F7FB',
  text: '#0E1A33',
} as const

export const theme = createTheme(
  {
    palette: {
      mode: 'light',
      primary: { main: brandColors.primary, contrastText: '#FFFFFF' },
      secondary: { main: brandColors.secondary, contrastText: '#FFFFFF' },
      background: { default: brandColors.background, paper: '#FFFFFF' },
      text: { primary: brandColors.text },
    },
    shape: { borderRadius: 8 },
    typography: {
      fontFamily: [
        'Inter',
        'system-ui',
        '-apple-system',
        '"Segoe UI"',
        'Roboto',
        '"Helvetica Neue"',
        'Arial',
        'sans-serif',
      ].join(','),
      h1: { fontWeight: 700 },
      h2: { fontWeight: 700 },
      h3: { fontWeight: 600 },
      h4: { fontWeight: 600 },
      h5: { fontWeight: 600 },
      h6: { fontWeight: 600 },
      button: { textTransform: 'none', fontWeight: 600 },
    },
    components: {
      MuiAppBar: {
        defaultProps: { elevation: 0 },
      },
      MuiPaper: {
        defaultProps: { elevation: 0 },
        styleOverrides: { outlined: { borderColor: '#E1E6EF' } },
      },
      MuiButton: {
        defaultProps: { disableElevation: true },
      },
      MuiTextField: {
        defaultProps: { size: 'small', fullWidth: true },
      },
    },
  },
  coreTrTR,
  // DataGrid dil paketi burada değil, tabloyu kullanan bileşende (localeText): temaya girerse
  // DataGrid kodu her sayfada indirilir.
  pickersTrTR,
)
