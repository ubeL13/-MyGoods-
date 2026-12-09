import { useSyncExternalStore } from 'react'

import type { TAuthResult, TSessionState } from './session.types'

/**
 * Состояние сессии живёт только в памяти вкладки.
 * Access-токен специально не кладём в localStorage или sessionStorage:
 * оттуда его прочитает любой внедрённый скрипт (XSS). После перезагрузки
 * страницы сессия восстанавливается через refresh-cookie (см. sessionActions).
 */

type TAccessToken = { token: string; expiresAt: number }

/** То, что видят компоненты: статус и пользователь, без токена */
let state: TSessionState = { status: 'loading' }
/** Токен хранится отдельно и наружу отдаётся только через getAccessToken */
let accessToken: TAccessToken | undefined
const listeners = new Set<() => void>()

function emit(next: TSessionState, nextToken?: TAccessToken) {
  state = next
  accessToken = nextToken
  listeners.forEach((listener) => listener())
}

export function subscribeSession(listener: () => void): () => void {
  listeners.add(listener)

  return () => listeners.delete(listener)
}

export function getSessionState(): TSessionState {
  return state
}

export function getAccessToken(): TAccessToken | undefined {
  return accessToken
}

export function applyAuthResult(result: TAuthResult) {
  emit(
    { status: 'authenticated', user: result.user },
    { token: result.accessToken, expiresAt: result.accessTokenExpiresAt },
  )
}

export function resetSession() {
  emit({ status: 'anonymous' })
}

/** Текущая сессия для компонентов: статус и пользователь, без токена. */
export function useSession(): TSessionState {
  return useSyncExternalStore(subscribeSession, getSessionState)
}
