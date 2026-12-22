/** Şirket bilgileri (01-PROJE-TANIMI.md §2). */
export interface CompanyInfo {
  title: string
  taxNumber: string
  taxOffice: string | null
  address: string | null
  city: string | null
  district: string | null
  phone: string | null
  email: string | null
}

export interface Company extends CompanyInfo {
  id: string
  isActive: boolean
  /** Ekstre PDF logosu yüklü mü (K-068). */
  hasLogo: boolean
}
