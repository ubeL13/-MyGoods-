import { API_ENDPOINTS, apiClient } from '@/shared/api'

import type { TAuthResult, TLoginValues } from '../model/session.types'

import type { TAuthResponseDto } from './auth.dto'
import { mapAuthResponseDto, mapLoginValues } from './auth.mapper'

/**
 * withCredentials нужен, чтобы браузер принял и отправил httpOnly-cookie
 * с refresh-токеном. Включаем только для /auth/*: остальным запросам
 * хватает access-токена в заголовке.
 * timeout — чтобы зависший запрос не держал блокировку между вкладками
 * (см. withCookieLock в sessionActions).
 */
const AUTH_REQUEST_CONFIG = { withCredentials: true, timeout: 15_000 }

export async function login(values: TLoginValues): Promise<TAuthResult> {
  const { data } = await apiClient.post<TAuthResponseDto>(
    API_ENDPOINTS.auth.login,
    mapLoginValues(values),
    AUTH_REQUEST_CONFIG,
  )

  return mapAuthResponseDto(data)
}

export async function refresh(): Promise<TAuthResult> {
  const { data } = await apiClient.post<TAuthResponseDto>(
    API_ENDPOINTS.auth.refresh,
    undefined,
    AUTH_REQUEST_CONFIG,
  )

  return mapAuthResponseDto(data)
}

export async function logout(): Promise<void> {
  await apiClient.post(
    API_ENDPOINTS.auth.logout,
    undefined,
    AUTH_REQUEST_CONFIG,
  )
}
