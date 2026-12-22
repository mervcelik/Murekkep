import { combineReducers, configureStore } from '@reduxjs/toolkit'
import { setupListeners } from '@reduxjs/toolkit/query'
import { authSlice } from '@/shared/auth/slice'
import { baseApi } from '@/shared/api/baseApi'

const rootReducer = combineReducers({
  [authSlice.name]: authSlice.reducer,
  [baseApi.reducerPath]: baseApi.reducer,
})

export type RootState = ReturnType<typeof rootReducer>

/** Testlerde her test için temiz store kurmak üzere fabrika olarak dışa açılır. */
export function makeStore(preloadedState?: Partial<RootState>) {
  const store = configureStore({
    reducer: rootReducer,
    preloadedState,
    middleware: (getDefault) => getDefault().concat(baseApi.middleware),
  })
  setupListeners(store.dispatch)
  return store
}

export const store = makeStore()

export type AppStore = ReturnType<typeof makeStore>
export type AppDispatch = AppStore['dispatch']

// Hook'lar ayrı dosyada (app/hooks.ts): feature'lar store'u import etmeden kullanabilsin.
export { useAppDispatch, useAppSelector } from './hooks'
