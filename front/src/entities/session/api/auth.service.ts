import type { TAuthResult, TLoginValues } from '../model/session.types'

import { mapAuthResponseDto, mapLoginValues } from './auth.mapper'
import { loginMock, logoutMock, refreshMock } from './auth.mock'

// TODO(16.2): заменить моки на запросы к API, когда вход будет в develop:
//   login   → apiClient.post<TAuthResponseDto>(API_ENDPOINTS.auth.login, body, { withCredentials: true })
//   refresh → apiClient.post<TAuthResponseDto>(API_ENDPOINTS.auth.refresh, undefined, { withCredentials: true })
//   logout  → apiClient.post(API_ENDPOINTS.auth.logout, undefined, { withCredentials: true })
// withCredentials нужен, чтобы браузер отправил и принял httpOnly-cookie с refresh-токеном.

export async function login(values: TLoginValues): Promise<TAuthResult> {
  const data = await loginMock(mapLoginValues(values))

  return mapAuthResponseDto(data)
}

export async function refresh(): Promise<TAuthResult> {
  const data = await refreshMock()

  return mapAuthResponseDto(data)
}

export async function logout(): Promise<void> {
  await logoutMock()
}
