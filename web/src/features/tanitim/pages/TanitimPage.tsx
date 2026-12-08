import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Container from '@mui/material/Container'
import Typography from '@mui/material/Typography'
import { Link as RouterLink } from 'react-router'

/**
 * Geçici tanıtım sayfası (Faz 0). Bölümler ve content.ts Faz 1'de eklenecek.
 * Bu sayfa hiçbir API çağrısı yapmaz ve muhasebe ekranlarını import etmez.
 */
export default function TanitimPage() {
  return (
    <Container maxWidth="md" sx={{ py: { xs: 6, md: 10 }, textAlign: 'center' }}>
      <Box
        component="img"
        src="/murekkep-logo.png"
        alt="Mürekkep"
        sx={{ height: { xs: 72, md: 96 }, maxWidth: '100%', mb: 4 }}
      />
      <Typography variant="h4" component="h1" gutterBottom color="primary">
        İşinizin hesabı her zaman elinizde
      </Typography>
      <Typography color="text.secondary" sx={{ mb: 4 }}>
        Cari hesaplarınızı, alış ve satış faturalarınızı, tahsilat ve ödemelerinizi tek yerden takip
        edin.
      </Typography>
      <Button component={RouterLink} to="/giris" variant="contained" size="large">
        Giriş yap
      </Button>
    </Container>
  )
}
