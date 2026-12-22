import type { DebitCredit } from '@/features/hareketler'

export type CarryOverSource = 'Calculated' | 'Manual'

export interface CarryOver {
  id: string
  cariId: string
  cariTitle: string
  year: number
  amount: number
  debitCredit: DebitCredit
  source: CarryOverSource
  isStale: boolean
  calculatedAt: string | null
  updatedAt: string | null
}

/** `needsReminder`: devir yapılmamış ve önceki yılda hareket var (K-037). `staleYears`: güncel olmayan yıllar (K-065). */
export interface CarryOverStatus {
  year: number
  isDone: boolean
  isStale: boolean
  lastRunAt: string | null
  needsReminder: boolean
  carryOverCount: number
  manualCount: number
  staleCount: number
  staleYears: number[]
}

export interface ManualCarryOverConflict {
  carryOverId: string
  cariId: string
  cariTitle: string
  year: number
  manualAmount: number
  manualDebitCredit: DebitCredit
  calculatedAmount: number
  calculatedDebitCredit: DebitCredit | null
}

export interface RunCarryOverResult {
  year: number
  yearsProcessed: number[]
  created: number
  updated: number
  removed: number
  manualConflicts: ManualCarryOverConflict[]
}

export interface ManualCarryOverInput {
  cariId: string
  year: number
  amount: number
  debitCredit: DebitCredit
}
