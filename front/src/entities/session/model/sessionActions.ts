import { isTemporaryError } from '@/shared/lib'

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
/** Сервер временно недоступен — пробуем обновить сессию ещё раз */
const REFRESH_RETRY_MS = 30 * 1000

const COOKIE_LOCK_NAME = 'mygoods-auth-cookie'

/** Сообщения между вкладками: выход в одной вкладке завершает сессию во всех */
type TAuthBroadcast = { type: 'login' } | { type: 'logout' }

const channel =
  typeof BroadcastChannel === 'undefined'
    ? undefined
    : new BroadcastChannel('mygoods-auth')

let refreshTimer: ReturnType<typeof setTimeout> | undefined
let refreshInFlight: Promise<void> | undefined
let isInitialized = false
/** Растёт при каждом завершении сессии: по нему узнаём опоздавшие ответы */
let sessionVersion = 0

/**
 * Refresh-cookie одна на все вкладки, а refresh-токен одноразовый. Поэтому
 * запросы, которые её меняют, выполняем по очереди во всём браузере: иначе
 * ответы двух вкладок могут прийти не по порядку, в cookie останется старый
 * токен, и сервер примет его за украденный и завершит все сессии.
 */
async function withCookieLock<TResult>(
  action: () => Promise<TResult>,
): Promise<TResult> {
  // Вне https и localhost браузер не даёт Web Locks
  if (!('locks' in navigator)) return action()

  return await navigator.locks.request(COOKIE_LOCK_NAME, action)
}

function startRefreshTimer(delay: number) {
  clearTimeout(refreshTimer)
  refreshTimer = setTimeout(() => {
    refreshSession().catch(() => {
      // Ошибка уже обработана в runRefresh
    })
  }, delay)
}

function scheduleRefresh() {
  const access = getAccessToken()
  if (!access) return

  startRefreshTimer(
    Math.max(
      access.expiresAt - Date.now() - REFRESH_AHEAD_MS,
      MIN_REFRESH_DELAY_MS,
    ),
  )
}

function endSessionLocally() {
  sessionVersion += 1
  clearTimeout(refreshTimer)
  resetSession()
}

async function runRefresh(): Promise<void> {
  const version = sessionVersion

  try {
    const result = await withCookieLock(authApi.refresh)

    // Пока ждали ответ, пользователь вышел — сессию не возвращаем
    if (version !== sessionVersion) throw new Error('Сессия уже завершена.')

    applyAuthResult(result)
    scheduleRefresh()
  } catch (error) {
    if (version === sessionVersion) {
      const isSignedIn = getSessionState().status === 'authenticated'

      // Из-за обрыва сети или ошибки 5xx не разлогиниваем, а пробуем позже
      if (isSignedIn && isTemporaryError(error)) {
        startRefreshTimer(REFRESH_RETRY_MS)
      } else {
        endSessionLocally()
      }
    }

    throw error
  }
}

/**
 * Получить новый access-токен по refresh-cookie.
 * Несколько одновременных запросов (например, сразу пять ответов 401)
 * ждут один и тот же вызов, а не шлют пять refresh подряд.
 */
export function refreshSession(): Promise<void> {
  refreshInFlight ??= runRefresh().finally(() => {
    refreshInFlight = undefined
  })

  return refreshInFlight
}

export async function login(values: TLoginValues): Promise<TSessionUser> {
  const result = await withCookieLock(() => authApi.login(values))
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
    await withCookieLock(authApi.logout)
  } catch {
    // Сеть недоступна: вкладка уже закрыта для работы, но cookie осталась,
    // и после перезагрузки страницы сессия может восстановиться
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
