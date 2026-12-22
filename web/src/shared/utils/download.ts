/** Yetkili istekle indirilmiş dosya: geçici nesne adresi ve sunucunun verdiği ad. */
export interface DownloadedFile {
  url: string
  fileName: string
}

/**
 * `Content-Disposition` başlığından dosya adı. `filename*=UTF-8''…` (Türkçe ad) önceliklidir, yoksa `filename=`.
 */
export function fileNameFromDisposition(header: string | null, fallback: string): string {
  if (!header) return fallback
  const parts = header.split(';').map((p) => p.trim())
  const star = parts.find((p) => p.toLowerCase().startsWith('filename*='))
  if (star) {
    const value = star.slice('filename*='.length)
    const encoded = value.includes("''") ? value.slice(value.indexOf("''") + 2) : value
    try {
      return decodeURIComponent(encoded.replaceAll('"', '')) || fallback
    } catch {
      // bozuk kodlama: düz ada düş
    }
  }
  const plain = parts.find((p) => p.toLowerCase().startsWith('filename='))
  const name = plain?.slice('filename='.length).replaceAll('"', '').trim()
  return name || fallback
}

/** RTK Query `responseHandler`: başarılıysa blob'u nesne adresine çevirir, değilse hata gövdesini (JSON) döner. */
export const blobDownloadHandler =
  (fallbackName: string) =>
  async (response: Response): Promise<DownloadedFile | unknown> =>
    response.ok
      ? {
          url: URL.createObjectURL(await response.blob()),
          fileName: fileNameFromDisposition(
            response.headers.get('Content-Disposition'),
            fallbackName,
          ),
        }
      : response.json()

/** Tarayıcının indirme akışını başlatır ve geçici adresi bırakır. */
export function saveDownloadedFile(file: DownloadedFile) {
  const link = document.createElement('a')
  link.href = file.url
  link.download = file.fileName
  document.body.appendChild(link)
  link.click()
  link.remove()
  // İndirme başladıktan sonra bırakılır (hemen bırakmak bazı tarayıcılarda indirmeyi iptal eder).
  setTimeout(() => URL.revokeObjectURL(file.url), 10_000)
}
