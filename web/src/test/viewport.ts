/**
 * jsdom'da matchMedia yoktur. MUI'nin useMediaQuery'si için ekran genişliğini taklit eder.
 * Sadece (min-width) / (max-width) ifadelerini destekler — MUI breakpoint'leri bunları üretir.
 */
const DEFAULT_WIDTH = 1280
let currentWidth = DEFAULT_WIDTH

function evaluate(query: string, width: number): boolean {
  const conditions = [...query.matchAll(/\((min|max)-width:\s*([\d.]+)px\)/g)]
  if (conditions.length === 0) return false
  return conditions.every(([, kind, value]) => {
    const px = Number(value)
    return kind === 'min' ? width >= px : width <= px
  })
}

function install() {
  Object.defineProperty(window, 'matchMedia', {
    configurable: true,
    writable: true,
    value: (query: string): MediaQueryList => ({
      media: query,
      matches: evaluate(query, currentWidth),
      onchange: null,
      addListener: () => {},
      removeListener: () => {},
      addEventListener: () => {},
      removeEventListener: () => {},
      dispatchEvent: () => false,
    }),
  })
  Object.defineProperty(window, 'innerWidth', {
    configurable: true,
    writable: true,
    value: currentWidth,
  })
}

/** Testten önce çağrılır: ör. setViewportWidth(375) → mobil. */
export function setViewportWidth(width: number) {
  currentWidth = width
  install()
}

export function resetViewport() {
  setViewportWidth(DEFAULT_WIDTH)
}

install()
