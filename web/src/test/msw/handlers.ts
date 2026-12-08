import { http, HttpResponse } from 'msw'

/** Varsayılan handler'lar. Feature testleri kendi handler'larını `server.use` ile ekler. */
export const handlers = [http.get('/api/v1/health', () => HttpResponse.json({ status: 'Healthy' }))]
