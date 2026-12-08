import Box from '@mui/material/Box'
import { Outlet } from 'react-router'

/** Herkese açık tanıtım sayfasının kabı. Üst bant ve alt bilgi Faz 1'de tanıtım feature'ında. */
export default function PublicLayout() {
  return (
    <Box sx={{ minHeight: '100vh', bgcolor: 'background.default' }}>
      <Outlet />
    </Box>
  )
}
