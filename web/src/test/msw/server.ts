import { setupServer } from 'msw/node'
import { handlers } from './handlers'

/** Testlerde kullanılan sahte API sunucusu. Test içinde `server.use(...)` ile ek handler verilir. */
export const server = setupServer(...handlers)
