/** Ekrandaki cari ekstresi (GET /cariler/{id}/statement, JSON). */
export interface StatementRow {
  id: string
  date: string
  documentNo: string | null
  type: string
  typeLabel: string
  description: string | null
  dueDate: string | null
  debit: number
  credit: number
  balance: number
}

export interface Statement {
  company: { title: string; taxNumber: string }
  cari: { id: string; title: string; taxNumber: string; taxOffice: string | null }
  year: number
  periodStart: string
  periodEnd: string
  openingBalance: number
  rows: StatementRow[]
  totalDebit: number
  totalCredit: number
  closingBalance: number
}
