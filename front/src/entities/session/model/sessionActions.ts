import * as authApi from '../api/auth.service'

import type { TLoginValues, TSessionUser } from './session.types'
import {
  applyAuthResult,
  getAccessToken,
  getSessionState,
  resetSession,
} from './sessionStore'

/** Обновляем токен заранее, за минуту до истечения */
const REFRESH_AHEAD_MS = 60 * 1000
const MIN_REFRESH_DELAY_MS = 5 * 1000

/** Сообщения между вкладками: выход в одной вкладке завершает сессию во всех */
type TAuthBroadcast = { type: 'login' } | { type: 'logout' }

const channel =
  typeof BroadcastChannel === 'undefined'
    ? undefined
    : new BroadcastChannel('mygoods-auth')

let refreshTimer: ReturnType<typeof setTimeout> | undefined
let refreshInFlight: Promise<void> | undefined
let isInitialized = false

function scheduleRefresh() {
  clearTimeout(refreshTimer)

  const access = getAccessToken()
  if (!access) return

  const delay = Math.max(
    access.expiresAt - Date.now() - REFRESH_AHEAD_MS,
    MIN_REFRESH_DELAY_MS,
  )
  refreshTimer = setTimeout(() => {
    refreshSession().catch(() => {
      // Сессию уже сбросили в refreshSession, гварды отправят на вход
    })
  }, delay)
}

function endSessionLocally() {
  clearTimeout(refreshTimer)
  resetSession()
}

/**
 * Получить новый access-токен по refresh-cookie.
 * Несколько одновременных запросов (например, сразу пять ответов 401)
 * ждут один и тот же вызов, а не шлют пять refresh подряд.
 */
export function refreshSession(): Promise<void> {
  refreshInFlight ??= authApi
    .refresh()
    .then((result) => {
      applyAuthResult(result)
      scheduleRefresh()
    })
    .catch((error: unknown) => {
      endSessionLocally()
      throw error
    })
    .finally(() => {
      refreshInFlight = undefined
    })

  return refreshInFlight
}

export async function login(values: TLoginValues): Promise<TSessionUser> {
  const result = await authApi.login(values)
  applyAuthResult(result)
  scheduleRefresh()
  channel?.postMessage({ type: 'login' } satisfies TAuthBroadcast)

  return result.user
}

export async function logout(): Promise<void> {
  // Сначала забываем токен у себя, чтобы интерфейс сразу закрылся,
  // затем просим сервер отозвать refresh-токен и стереть cookie.
  endSessionLocally()
  channel?.postMessage({ type: 'logout' } satisfies TAuthBroadcast)

  try {
    await authApi.logout()
  } catch {
    // Сеть недоступна — локально сессия уже завершена, cookie истечёт сама
  }
}

/**
 * Восстановить сессию при открытии приложения. Вызывается один раз.
 * Если refresh-cookie нет или она истекла — пользователь анонимный.
 */
export function initSession() {
  if (isInitialized) return
  isInitialized = true

  channel?.addEventListener(
    'message',
    (event: MessageEvent<TAuthBroadcast>) => {
      if (event.data.type === 'logout') {
        endSessionLocally()
      }
      if (
        event.data.type === 'login' &&
        getSessionState().status !== 'authenticated'
      ) {
        refreshSession().catch(() => {})
      }
    },
  )

  refreshSession().catch(() => {})
}

/**
 * Токен для заголовка Authorization. Если он вот-вот истечёт
 * (например, вкладка спала и таймер не сработал), сначала обновляем.
 */
export async function getValidAccessToken(): Promise<string | undefined> {
  const access = getAccessToken()
  if (!access) return undefined

  if (access.expiresAt - Date.now() < MIN_REFRESH_DELAY_MS) {
    await refreshSession()

    return getAccessToken()?.token
  }

  return access.token
}
