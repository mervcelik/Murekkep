/// <reference types="vitest/config" />
import { fileURLToPath, URL } from 'node:url'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'
import { securityHeaders } from './security-headers.ts'

// API geliştirmede ayrı portta çalışır; /api istekleri oraya yönlendirilir.
// Böylece tarayıcı açısından API ve web aynı kökenden gelir (cookie ve CORS basit kalır).
const apiTarget = process.env.VITE_API_PROXY_TARGET ?? 'http://localhost:5080'

export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },
  build: {
    rolldownOptions: {
      output: {
        // Kütüphaneler ayrı, uzun süre önbellekte kalan parçalara bölünür.
        codeSplitting: {
          groups: [
            // DataGrid (ve sadece onun kullandığı sanallaştırıcı) yalnızca Excel aktarım sayfasında yüklenir.
            // Ortak bağımlılıklar (MUI, clsx…) daha yüksek öncelikli gruplara düşer; yoksa her sayfada
            // DataGrid parçası da indirilir.
            {
              name: 'mui',
              test: /node_modules[\\/]@(mui[\\/](?!x-data-grid|x-virtualizer)|emotion[\\/])/,
              priority: 3,
            },
            {
              name: 'react',
              test: /node_modules[\\/](react|react-dom|react-router|scheduler)[\\/]/,
              priority: 4,
            },
            {
              name: 'vendor',
              test: /node_modules[\\/](?!@mui[\\/]x-(data-grid|virtualizer)|@tiptap[\\/]|prosemirror-|linkifyjs|orderedmap|rope-sequence|w3c-keyname)/,
              priority: 2,
            },
            {
              name: 'data-grid',
              test: /node_modules[\\/]@mui[\\/]x-(data-grid|virtualizer)/,
              priority: 1,
            },
            // Zengin metin düzenleyici (TipTap/ProseMirror) sadece mail ekranlarında ve gönderim penceresi
            // açıldığında yüklenir; DataGrid gibi en düşük öncelikte, ortak bağımlılıklar üst gruplarda kalır.
            {
              name: 'editor',
              test: /node_modules[\\/](@tiptap|prosemirror-[a-z-]+|linkifyjs|orderedmap|rope-sequence|w3c-keyname)[\\/]/,
              priority: 0,
            },
          ],
        },
      },
    },
  },
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '/api': { target: apiTarget, changeOrigin: false },
    },
  },
  // E2E üretim derlemesini yayındakiyle aynı güvenlik başlıkları altında dener.
  preview: { headers: securityHeaders },
  test: {
    environment: 'jsdom',
    globals: false,
    setupFiles: ['./src/test/setup.ts'],
    include: ['src/**/*.test.{ts,tsx}'],
    css: false,
    // Rota düzeyindeki testler (lazy sayfa + MSW) paralel çalışırken 5 sn varsayılanını aşabiliyor.
    testTimeout: 15_000,
  },
})
