import type { ReactNode } from 'react'
import CssBaseline from '@mui/material/CssBaseline'
import { ThemeProvider } from '@mui/material/styles'
import { LocalizationProvider } from '@mui/x-date-pickers/LocalizationProvider'
import { AdapterDayjs } from '@mui/x-date-pickers/AdapterDayjs'
import { Provider as ReduxProvider } from 'react-redux'
import 'dayjs/locale/tr'
import { theme } from './theme'
import { store as defaultStore, type AppStore } from './store'

interface AppProvidersProps {
  children: ReactNode
  /** Testlerde ayrı store vermek için. */
  store?: AppStore
}

export function AppProviders({ children, store = defaultStore }: AppProvidersProps) {
  return (
    <ReduxProvider store={store}>
      <ThemeProvider theme={theme}>
        <LocalizationProvider dateAdapter={AdapterDayjs} adapterLocale="tr">
          <CssBaseline />
          {children}
        </LocalizationProvider>
      </ThemeProvider>
    </ReduxProvider>
  )
}
