import type { TUserRole } from '@/shared/config/roles'

export type TEmployeeDto = {
  id: string
  login: string
  fullName: string
  role: TUserRole
  isActive: boolean
  createdAt: string
  updatedAt: string
}

export type TEmployeesPageDto = {
  data: TEmployeeDto[]
  meta: {
    page: number
    limit: number
    total: number
    totalPages: number
  }
}

export type TEmployeesQueryDto = {
  search?: string
  role?: TUserRole
  isActive?: boolean
  page: number
  limit: number
}

export type TEmployeeCreateDto = {
  login: string
  fullName: string
  role: TUserRole
  password: string
}

export type TEmployeeEditDto = {
  fullName: string
  role: TUserRole
}
