import { useEffect } from 'react'
import AppBar from '@mui/material/AppBar'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Card from '@mui/material/Card'
import CardContent from '@mui/material/CardContent'
import Container from '@mui/material/Container'
import Grid from '@mui/material/Grid'
import Link from '@mui/material/Link'
import Stack from '@mui/material/Stack'
import Toolbar from '@mui/material/Toolbar'
import Typography from '@mui/material/Typography'
import AccountBalanceWalletOutlined from '@mui/icons-material/AccountBalanceWalletOutlined'
import AssessmentOutlined from '@mui/icons-material/AssessmentOutlined'
import AutorenewOutlined from '@mui/icons-material/AutorenewOutlined'
import EmailOutlined from '@mui/icons-material/EmailOutlined'
import PeopleAltOutlined from '@mui/icons-material/PeopleAltOutlined'
import PhoneOutlined from '@mui/icons-material/PhoneOutlined'
import PictureAsPdfOutlined from '@mui/icons-material/PictureAsPdfOutlined'
import ReceiptLongOutlined from '@mui/icons-material/ReceiptLongOutlined'
import type { SvgIconComponent } from '@mui/icons-material'
import { useSelector } from 'react-redux'
import { Link as RouterLink } from 'react-router'
import { hasSessionHint } from '@/shared/auth/slice'
import { tanitimContent as content, telHref } from '../content'

const featureIcons: Record<(typeof content.features)[number]['icon'], SvgIconComponent> = {
  cari: PeopleAltOutlined,
  fatura: ReceiptLongOutlined,
  ekstre: PictureAsPdfOutlined,
  rapor: AssessmentOutlined,
  mail: EmailOutlined,
  devir: AutorenewOutlined,
}

interface StateWithAuth {
  auth: { status: string; user: { role: string } | null }
}

/**
 * Herkese açık tanıtım sayfası (01-PROJE-TANIMI.md §3.1). Hiçbir API çağrısı yapmaz (K-039) ve muhasebe
 * ekranlarının kodunu import etmez. Oturum varsa "Giriş yap" yerine "Panele git" gösterir.
 */
export default function TanitimPage() {
  const auth = useSelector((s: StateWithAuth) => s.auth)
  const loggedIn =
    auth.status === 'authenticated' || (auth.status === 'unknown' && hasSessionHint())
  const panelPath = auth.user?.role === 'SystemAdmin' ? '/admin' : '/panel'

  useEffect(() => {
    document.title = content.meta.title
    document
      .querySelector('meta[name="description"]')
      ?.setAttribute('content', content.meta.description)
  }, [])

  const primaryAction = loggedIn ? (
    <Button component={RouterLink} to={panelPath} variant="contained" color="secondary">
      Panele git
    </Button>
  ) : (
    <Button component={RouterLink} to="/giris" variant="contained" color="secondary">
      Giriş yap
    </Button>
  )

  return (
    <>
      <AppBar
        position="sticky"
        color="inherit"
        elevation={0}
        sx={{ borderBottom: 1, borderColor: 'divider' }}
      >
        <Container maxWidth="lg">
          <Toolbar disableGutters sx={{ justifyContent: 'space-between', gap: 2 }}>
            <Box
              component="img"
              src="/murekkep-logo.png"
              alt="Mürekkep"
              sx={{ height: { xs: 32, sm: 40 } }}
            />
            {primaryAction}
          </Toolbar>
        </Container>
      </AppBar>

      <Box component="main">
        {/* Ana mesaj */}
        <Container maxWidth="md" sx={{ py: { xs: 6, md: 10 }, textAlign: 'center' }}>
          <Box
            component="img"
            src="/murekkep-logo.png"
            alt="Mürekkep"
            sx={{ height: { xs: 64, md: 96 }, maxWidth: '100%', mb: 4 }}
          />
          <Typography
            variant="h3"
            component="h1"
            color="primary"
            sx={{ fontSize: { xs: '1.9rem', md: '2.8rem' }, fontWeight: 700 }}
            gutterBottom
          >
            {content.hero.slogan}
          </Typography>
          <Typography
            color="text.secondary"
            sx={{ mb: 4, fontSize: { xs: '1rem', md: '1.15rem' } }}
          >
            {content.hero.description}
          </Typography>
          <Stack
            direction={{ xs: 'column', sm: 'row' }}
            spacing={2}
            sx={{ justifyContent: 'center' }}
          >
            {loggedIn ? (
              <Button component={RouterLink} to={panelPath} variant="contained" size="large">
                Panele git
              </Button>
            ) : (
              <Button component={RouterLink} to="/giris" variant="contained" size="large">
                Giriş yap
              </Button>
            )}
            <Button href="#iletisim" variant="outlined" size="large">
              İletişime geçin
            </Button>
          </Stack>
        </Container>

        {/* Özellikler */}
        <Box
          component="section"
          aria-labelledby="ozellikler"
          sx={{ bgcolor: 'background.paper', py: { xs: 6, md: 8 } }}
        >
          <Container maxWidth="lg">
            <Typography
              id="ozellikler"
              variant="h4"
              component="h2"
              sx={{ textAlign: 'center', mb: 4, fontSize: { xs: '1.5rem', md: '2rem' } }}
            >
              Neler yapabilirsiniz?
            </Typography>
            <Grid container spacing={3}>
              {content.features.map((feature) => {
                const Icon = featureIcons[feature.icon]
                return (
                  <Grid key={feature.title} size={{ xs: 12, sm: 6, md: 4 }}>
                    <Card variant="outlined" sx={{ height: '100%' }}>
                      <CardContent>
                        <Icon color="secondary" sx={{ fontSize: 36, mb: 1 }} />
                        <Typography variant="h6" component="h3" gutterBottom>
                          {feature.title}
                        </Typography>
                        <Typography color="text.secondary" variant="body2">
                          {feature.text}
                        </Typography>
                      </CardContent>
                    </Card>
                  </Grid>
                )
              })}
            </Grid>
          </Container>
        </Box>

        {/* Nasıl çalışır */}
        <Box component="section" aria-labelledby="nasil-calisir" sx={{ py: { xs: 6, md: 8 } }}>
          <Container maxWidth="lg">
            <Typography
              id="nasil-calisir"
              variant="h4"
              component="h2"
              sx={{ textAlign: 'center', mb: 4, fontSize: { xs: '1.5rem', md: '2rem' } }}
            >
              Nasıl çalışır?
            </Typography>
            <Grid container spacing={3} component="ol" sx={{ listStyle: 'none', p: 0, m: 0 }}>
              {content.steps.map((step, index) => (
                <Grid key={step.title} size={{ xs: 12, md: 4 }} component="li">
                  <Stack direction="row" spacing={2} sx={{ alignItems: 'flex-start' }}>
                    <Box
                      aria-hidden
                      sx={{
                        flexShrink: 0,
                        width: 40,
                        height: 40,
                        borderRadius: '50%',
                        bgcolor: 'primary.main',
                        color: 'primary.contrastText',
                        display: 'grid',
                        placeItems: 'center',
                        fontWeight: 700,
                      }}
                    >
                      {index + 1}
                    </Box>
                    <Box>
                      <Typography variant="h6" component="h3">
                        {step.title}
                      </Typography>
                      <Typography color="text.secondary" variant="body2">
                        {step.text}
                      </Typography>
                    </Box>
                  </Stack>
                </Grid>
              ))}
            </Grid>
          </Container>
        </Box>

        {/* İletişim */}
        <Box
          id="iletisim"
          component="section"
          aria-labelledby="iletisim-baslik"
          sx={{ bgcolor: 'primary.main', color: 'primary.contrastText', py: { xs: 6, md: 8 } }}
        >
          <Container maxWidth="md" sx={{ textAlign: 'center' }}>
            <Typography
              id="iletisim-baslik"
              variant="h4"
              component="h2"
              gutterBottom
              sx={{ fontSize: { xs: '1.5rem', md: '2rem' } }}
            >
              {content.contact.title}
            </Typography>
            <Typography sx={{ mb: 3, opacity: 0.9 }}>{content.contact.text}</Typography>
            <Stack
              direction={{ xs: 'column', sm: 'row' }}
              spacing={{ xs: 1.5, sm: 4 }}
              sx={{ justifyContent: 'center', alignItems: 'center' }}
            >
              <Link
                href={`mailto:${content.contact.email}`}
                color="inherit"
                underline="hover"
                sx={{ display: 'flex', alignItems: 'center', gap: 1 }}
              >
                <EmailOutlined /> {content.contact.email}
              </Link>
              <Link
                href={telHref(content.contact.phone)}
                color="inherit"
                underline="hover"
                sx={{ display: 'flex', alignItems: 'center', gap: 1 }}
              >
                <PhoneOutlined /> {content.contact.phoneDisplay}
              </Link>
            </Stack>
          </Container>
        </Box>
      </Box>

      <Box component="footer" sx={{ py: 3, textAlign: 'center' }}>
        <Typography
          variant="body2"
          color="text.secondary"
          sx={{ display: 'flex', alignItems: 'center', justifyContent: 'center', gap: 1 }}
        >
          <AccountBalanceWalletOutlined fontSize="small" /> {content.footer.text} · ©{' '}
          {new Date().getFullYear()}
        </Typography>
      </Box>
    </>
  )
}
