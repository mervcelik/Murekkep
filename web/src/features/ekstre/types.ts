export type ExportJobStatus = 'Queued' | 'Running' | 'Completed' | 'Failed'

/** Arka planda hazırlanan dışa aktarma (toplu ekstre ZIP'i). Hazırsa `fileId` ile indirilir. */
export interface ExportJob {
  id: string
  kind: 'StatementsZip'
  year: number
  status: ExportJobStatus
  processed: number
  total: number
  fileId: string | null
  fileName: string | null
  error: string | null
  createdAt: string
  completedAt: string | null
}
