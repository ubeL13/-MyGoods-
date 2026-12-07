import { API_ENDPOINTS, apiClient, type TPaginatedResponse } from '@/shared/api'

import type {
  TWriteOff,
  TWriteOffCreateValues,
  TWriteOffsQuery,
} from '../model/writeOff.types'

import type {
  TWriteOffCreateDto,
  TWriteOffDto,
  TWriteOffRejectDto,
  TWriteOffsPageDto,
} from './writeOff.dto'
import {
  mapWriteOffDto,
  mapWriteOffsPageDto,
  mapWriteOffsQuery,
} from './writeOff.mapper'

export async function getWriteOffs(
  query: TWriteOffsQuery,
): Promise<TPaginatedResponse<TWriteOff>> {
  const { data } = await apiClient.get<TWriteOffsPageDto>(
    API_ENDPOINTS.writeOffs.list,
    { params: mapWriteOffsQuery(query) },
  )

  return mapWriteOffsPageDto(data)
}

export async function createWriteOff(
  values: TWriteOffCreateValues,
): Promise<TWriteOff> {
  const body: TWriteOffCreateDto = values

  const { data } = await apiClient.post<TWriteOffDto>(
    API_ENDPOINTS.writeOffs.list,
    body,
  )

  return mapWriteOffDto(data)
}

export async function getWriteOffById(writeOffId: string): Promise<TWriteOff> {
  const { data } = await apiClient.get<TWriteOffDto>(
    API_ENDPOINTS.writeOffs.byId(writeOffId),
  )

  return mapWriteOffDto(data)
}

export async function approveWriteOff(writeOffId: string): Promise<TWriteOff> {
  const { data } = await apiClient.post<TWriteOffDto>(
    API_ENDPOINTS.writeOffs.approve(writeOffId),
  )

  return mapWriteOffDto(data)
}

export async function rejectWriteOff(
  writeOffId: string,
  reason: string,
): Promise<TWriteOff> {
  const body: TWriteOffRejectDto = { reason }

  const { data } = await apiClient.post<TWriteOffDto>(
    API_ENDPOINTS.writeOffs.reject(writeOffId),
    body,
  )

  return mapWriteOffDto(data)
}
