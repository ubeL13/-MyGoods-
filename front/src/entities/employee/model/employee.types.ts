import type { TPaginationParams } from '@/shared/api'
import type { TUserRole } from '@/shared/config/roles'

export type TEmployee = {
  id: string
  login: string
  fullName: string
  role: TUserRole
  isActive: boolean
}

export type TEmployeeCreateValues = {
  login: string
  fullName: string
  role: TUserRole
  password: string
}

export type TEmployeeEditValues = Pick<
  TEmployeeCreateValues,
  'fullName' | 'role'
>

export type TEmployeesFilters = {
  search?: string
  role?: TUserRole
  /** Не указано — и активные, и заблокированные */
  isActive?: boolean
}

export type TEmployeesQuery = TPaginationParams & TEmployeesFilters
