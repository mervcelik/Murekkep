/** Cari kartın kullanıcı tarafından girilen alanları (01-PROJE-TANIMI.md §4). */
export interface CariInfo {
  title: string
  taxNumber: string
  taxOffice: string | null
  email: string | null
  phone: string | null
  address: string | null
  city: string | null
  district: string | null
  contactPerson: string | null
  note: string | null
}

export interface Cari extends CariInfo {
  id: string
  currency: string
  isActive: boolean
  createdAt: string
}

export interface CariListItem {
  id: string
  title: string
  taxNumber: string
  city: string | null
  phone: string | null
  email: string | null
  isActive: boolean
}

export interface CariListParams {
  search?: string
  isActive?: boolean
  page: number
  pageSize: number
}
