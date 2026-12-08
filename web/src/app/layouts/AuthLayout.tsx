import Box from '@mui/material/Box'
import Paper from '@mui/material/Paper'
import { Outlet } from 'react-router'

/** Giriş ve şifre sayfaları: ortada tek kart, üstte logo. */
export default function AuthLayout() {
  return (
    <Box
      sx={{
        minHeight: '100vh',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        p: 2,
      }}
    >
      <Paper variant="outlined" sx={{ width: '100%', maxWidth: 420, p: { xs: 3, sm: 4 } }}>
        <Box sx={{ display: 'flex', justifyContent: 'center', mb: 3 }}>
          <Box component="img" src="/murekkep-logo.png" alt="Mürekkep" sx={{ height: 56 }} />
        </Box>
        <Outlet />
      </Paper>
    </Box>
  )
}
