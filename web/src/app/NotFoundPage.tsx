import Button from '@mui/material/Button'
import Container from '@mui/material/Container'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router'

export default function NotFoundPage() {
  return (
    <Container maxWidth="sm" sx={{ py: 10, textAlign: 'center' }}>
      <Typography variant="h4" component="h1" gutterBottom>
        Sayfa bulunamadı
      </Typography>
      <Typography color="text.secondary" sx={{ mb: 3 }}>
        Aradığınız sayfa taşınmış ya da hiç var olmamış olabilir.
      </Typography>
      <Button component={RouterLink} to="/" variant="outlined">
        Ana sayfaya dön
      </Button>
    </Container>
  )
}
