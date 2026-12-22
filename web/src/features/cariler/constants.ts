/** Aramanın sunucuya gitmeden önce beklediği süre (her tuşta istek atılmaz). */
export const SEARCH_DEBOUNCE_MS = 300

export const CARILER_PATH = '/panel/cariler'
export const cariPath = (id: string) => `${CARILER_PATH}/${id}`
