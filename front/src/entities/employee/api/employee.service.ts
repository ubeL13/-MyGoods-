import { API_ENDPOINTS, apiClient, type TPaginatedResponse } from '@/shared/api'

import type {
  TEmployee,
  TEmployeeCreateValues,
  TEmployeeEditValues,
  TEmployeesQuery,
} from '../model/employee.types'

import type { TEmployeeDto, TEmployeesPageDto } from './employee.dto'
import {
  mapEmployeeDto,
  mapEmployeesPageDto,
  mapEmployeesQuery,
  toEmployeeCreateDto,
  toEmployeeEditDto,
} from './employee.mapper'

export async function getEmployees(
  query: TEmployeesQuery,
): Promise<TPaginatedResponse<TEmployee>> {
  const { data } = await apiClient.get<TEmployeesPageDto>(
    API_ENDPOINTS.employees.list,
    { params: mapEmployeesQuery(query) },
  )

  return mapEmployeesPageDto(data)
}

export async function createEmployee(
  values: TEmployeeCreateValues,
): Promise<TEmployee> {
  const { data } = await apiClient.post<TEmployeeDto>(
    API_ENDPOINTS.employees.list,
    toEmployeeCreateDto(values),
  )

  return mapEmployeeDto(data)
}

export async function updateEmployee(
  employeeId: string,
  values: TEmployeeEditValues,
): Promise<TEmployee> {
  const { data } = await apiClient.put<TEmployeeDto>(
    API_ENDPOINTS.employees.byId(employeeId),
    toEmployeeEditDto(values),
  )

  return mapEmployeeDto(data)
}

export async function setEmployeeActive(
  employeeId: string,
  isActive: boolean,
): Promise<TEmployee> {
  const { data } = await apiClient.patch<TEmployeeDto>(
    API_ENDPOINTS.employees.active(employeeId),
    { isActive },
  )

  return mapEmployeeDto(data)
}

export async function setEmployeePassword(
  employeeId: string,
  password: string,
): Promise<void> {
  await apiClient.post(API_ENDPOINTS.employees.password(employeeId), {
    password,
  })
}
