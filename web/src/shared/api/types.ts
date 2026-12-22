/** API'nin sayfalı liste yanıtı (`page`, `pageSize`, `totalCount`). */
export interface PagedList<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  hasPrevious: boolean
  hasNext: boolean
}
