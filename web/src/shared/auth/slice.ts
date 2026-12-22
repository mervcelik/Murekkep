import { createSlice, type PayloadAction } from '@reduxjs/toolkit'
import type { AuthResponse, CurrentUser } from './types'

/**
 * Oturum durumu. Access token SADECE bellekte tutulur, localStorage'a yazılmaz (K-011).
 * - `unknown`: sayfa yeni açıldı, sessiz yenileme henüz denenmedi
 * - `authenticated` / `anonymous`
 */
export type SessionStatus = 'unknown' | 'authenticated' | 'anonymous'

export interface AuthState {
  accessToken: string | null
  user: CurrentUser | null
  status: SessionStatus
  /** Oturum beklenmedik şekilde bittiyse giriş ekranında gösterilecek açıklama. */
  notice: string | null
}

const initialState: AuthState = {
  accessToken: null,
  user: null,
  status: 'unknown',
  notice: null,
}

/**
 * Tanıtım sayfasının API çağırmadan "Panele git" gösterebilmesi için sadece "bu tarayıcıda oturum var"
 * ipucu saklanır. Token veya kişisel veri DEĞİLDİR.
 */
export const SESSION_HINT_KEY = 'murekkep.oturum'

function setSessionHint(active: boolean) {
  try {
    if (active) localStorage.setItem(SESSION_HINT_KEY, '1')
    else localStorage.removeItem(SESSION_HINT_KEY)
  } catch {
    // Gizli modda depolama kapalı olabilir; ipucu isteğe bağlıdır.
  }
}

export function hasSessionHint(): boolean {
  try {
    return localStorage.getItem(SESSION_HINT_KEY) === '1'
  } catch {
    return false
  }
}

export const authSlice = createSlice({
  name: 'auth',
  initialState,
  reducers: {
    sessionStarted(state, action: PayloadAction<AuthResponse>) {
      state.accessToken = action.payload.accessToken
      state.user = action.payload.user
      state.status = 'authenticated'
      state.notice = null
      setSessionHint(true)
    },
    userUpdated(state, action: PayloadAction<CurrentUser>) {
      state.user = action.payload
    },
    /** Kullanıcı çıkış yaptı ya da oturum sona erdi (refresh başarısız). */
    sessionEnded(state, action: PayloadAction<{ notice?: string } | undefined>) {
      state.accessToken = null
      state.user = null
      state.status = 'anonymous'
      state.notice = action.payload?.notice ?? null
      setSessionHint(false)
    },
    noticeDismissed(state) {
      state.notice = null
    },
  },
})

export const { sessionStarted, userUpdated, sessionEnded, noticeDismissed } = authSlice.actions

interface StateWithAuth {
  auth: AuthState
}

export const selectAuth = (state: StateWithAuth) => state.auth
export const selectCurrentUser = (state: StateWithAuth) => state.auth.user
