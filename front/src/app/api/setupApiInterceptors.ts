import type { AxiosError, InternalAxiosRequestConfig } from 'axios'

import { getValidAccessToken, refreshSession } from '@/entities/session'
import { API_ENDPOINTS, apiClient } from '@/shared/api'

type TRetryableConfig = InternalAxiosRequestConfig & { _isRetry?: boolean }

const AUTH_URLS = new Set<string>(Object.values(API_ENDPOINTS.auth))

function isAuthRequest(config: InternalAxiosRequestConfig | undefined) {
  return config?.url !== undefined && AUTH_URLS.has(config.url)
}

let isConfigured = false

/**
 * 1. К каждому запросу (кроме /auth/*) добавляем Authorization: Bearer.
 * 2. На 401 один раз обновляем сессию и повторяем запрос.
 *    Не вышло — сессия сброшена, гварды отправят на страницу входа.
 */
export function setupApiInterceptors() {
  if (isConfigured) return
  isConfigured = true

  apiClient.interceptors.request.use(async (config) => {
    if (isAuthRequest(config)) return config

    const token = await getValidAccessToken().catch(() => undefined)
    if (token) config.headers.Authorization = `Bearer ${token}`

    return config
  })

  apiClient.interceptors.response.use(
    (response) => response,
    async (error: AxiosError) => {
      const config = error.config as TRetryableConfig | undefined

      if (
        error.response?.status !== 401 ||
        !config ||
        config._isRetry ||
        isAuthRequest(config)
      ) {
        throw error
      }

      config._isRetry = true
      await refreshSession().catch(() => {
        throw error
      })

      return apiClient(config)
    },
  )
}
