import { createSlice, type PayloadAction } from '@reduxjs/toolkit'

/**
 * Oturum durumu. Access token SADECE bellekte tutulur, localStorage'a yazılmaz (K-011).
 * Giriş/refresh akışları Faz 1'de eklenecek.
 */
export interface AuthState {
  accessToken: string | null
}

const initialState: AuthState = {
  accessToken: null,
}

export const authSlice = createSlice({
  name: 'auth',
  initialState,
  reducers: {
    accessTokenReceived(state, action: PayloadAction<string>) {
      state.accessToken = action.payload
    },
    loggedOut(state) {
      state.accessToken = null
    },
  },
})

export const { accessTokenReceived, loggedOut } = authSlice.actions
