import type { TPaginatedResponse } from '@/shared/api'

import type {
  TEmployee,
  TEmployeeCreateValues,
  TEmployeeEditValues,
  TEmployeesQuery,
} from '../model/employee.types'

import type {
  TEmployeeCreateDto,
  TEmployeeDto,
  TEmployeeEditDto,
  TEmployeesPageDto,
  TEmployeesQueryDto,
} from './employee.dto'

export function mapEmployeeDto(dto: TEmployeeDto): TEmployee {
  return {
    id: dto.id,
    login: dto.login,
    fullName: dto.fullName,
    role: dto.role,
    isActive: dto.isActive,
  }
}

export function mapEmployeesPageDto(
  dto: TEmployeesPageDto,
): TPaginatedResponse<TEmployee> {
  return {
    items: dto.data.map(mapEmployeeDto),
    page: dto.meta.page,
    pageSize: dto.meta.limit,
    totalCount: dto.meta.total,
  }
}

export function mapEmployeesQuery(query: TEmployeesQuery): TEmployeesQueryDto {
  return {
    search: query.search?.trim() || undefined,
    role: query.role,
    isActive: query.isActive,
    page: query.page,
    limit: query.pageSize,
  }
}

export function toEmployeeCreateDto(
  values: TEmployeeCreateValues,
): TEmployeeCreateDto {
  return {
    login: values.login.trim().toLowerCase(),
    fullName: values.fullName.trim(),
    role: values.role,
    // Пробелы в пароле значимы, поэтому его не обрезаем
    password: values.password,
  }
}

export function toEmployeeEditDto(
  values: TEmployeeEditValues,
): TEmployeeEditDto {
  return {
    fullName: values.fullName.trim(),
    role: values.role,
  }
}
