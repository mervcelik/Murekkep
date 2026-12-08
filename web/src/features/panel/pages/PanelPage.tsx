import Typography from '@mui/material/Typography'

/** Geçici ana ekran (Faz 0). Özet kartları ve hızlı işlemler Faz 1 ve Faz 7'de. */
export default function PanelPage() {
  return (
    <>
      <Typography variant="h5" component="h1" gutterBottom>
        Ana ekran
      </Typography>
      <Typography color="text.secondary">Özet kartları sonraki fazlarda eklenecek.</Typography>
    </>
  )
}
