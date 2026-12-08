import js from '@eslint/js'
import prettier from 'eslint-config-prettier'
import reactHooks from 'eslint-plugin-react-hooks'
import reactRefresh from 'eslint-plugin-react-refresh'
import globals from 'globals'
import tseslint from 'typescript-eslint'

// CLAUDE.md: component içinde doğrudan fetch/axios yasak.
// Tüm API çağrıları feature'ın api.ts dosyasındaki RTK Query endpoint'leriyle yapılır.
const noDirectHttp = {
  'no-restricted-globals': [
    'error',
    {
      name: 'fetch',
      message:
        "Doğrudan fetch yasak. Feature'ın api.ts dosyasında RTK Query endpoint'i tanımlayın.",
    },
    {
      name: 'XMLHttpRequest',
      message: "Doğrudan XMLHttpRequest yasak. RTK Query endpoint'i kullanın.",
    },
  ],
  'no-restricted-properties': [
    'error',
    {
      object: 'window',
      property: 'fetch',
      message: "Doğrudan fetch yasak. RTK Query endpoint'i kullanın.",
    },
    {
      object: 'globalThis',
      property: 'fetch',
      message: "Doğrudan fetch yasak. RTK Query endpoint'i kullanın.",
    },
  ],
  'no-restricted-imports': [
    'error',
    {
      paths: [{ name: 'axios', message: "axios kullanılmaz. RTK Query endpoint'i kullanın." }],
      patterns: [
        { group: ['axios/*'], message: "axios kullanılmaz. RTK Query endpoint'i kullanın." },
      ],
    },
  ],
}

export default tseslint.config(
  { ignores: ['dist', 'coverage', 'playwright-report', 'test-results', 'src/shared/types/api.ts'] },
  {
    files: ['**/*.{ts,tsx}'],
    extends: [js.configs.recommended, ...tseslint.configs.recommended],
    languageOptions: {
      ecmaVersion: 2023,
      globals: globals.browser,
    },
    plugins: {
      'react-hooks': reactHooks,
      'react-refresh': reactRefresh,
    },
    rules: {
      ...reactHooks.configs.recommended.rules,
      'react-refresh/only-export-components': ['warn', { allowConstantExport: true }],
      '@typescript-eslint/consistent-type-imports': 'error',
    },
  },
  {
    files: ['src/features/**/*.{ts,tsx}', 'src/shared/components/**/*.{ts,tsx}'],
    ignores: ['**/__tests__/**', '**/*.test.{ts,tsx}'],
    rules: noDirectHttp,
  },
  {
    files: ['vite.config.ts', 'playwright.config.ts', 'e2e/**/*.ts'],
    languageOptions: { globals: globals.node },
  },
  prettier,
)
