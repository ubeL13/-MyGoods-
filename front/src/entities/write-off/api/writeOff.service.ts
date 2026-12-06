import { API_ENDPOINTS, apiClient, type TPaginatedResponse } from '@/shared/api'

import type {
  TWriteOff,
  TWriteOffCreateValues,
  TWriteOffsQuery,
} from '../model/writeOff.types'

import type {
  TWriteOffCreateDto,
  TWriteOffDto,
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
