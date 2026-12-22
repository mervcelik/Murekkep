import type { CompanyInfo } from '@/features/company'

export type { PagedList } from '@/shared/api/types'

export interface AdminCompanyListItem {
  id: string
  title: string
  taxNumber: string
  userCount: number
  createdAt: string
  isActive: boolean
}

export interface AdminCompany extends CompanyInfo {
  id: string
  isActive: boolean
  userCount: number
  createdAt: string
}

export interface AdminUser {
  id: string
  fullName: string
  email: string
  isActive: boolean
  mustChangePassword: boolean
  lastLoginAt: string | null
  createdAt: string
}

export interface CompanyListParams {
  search?: string
  isActive?: boolean
  page: number
  pageSize: number
}

export interface CreateUserRequest {
  fullName: string
  email: string
  temporaryPassword: string
}
