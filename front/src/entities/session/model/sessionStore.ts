import { useSyncExternalStore } from 'react'

import type { TAuthResult, TSessionState } from './session.types'

/**
 * Состояние сессии живёт только в памяти вкладки.
 * Access-токен специально не кладём в localStorage или sessionStorage:
 * оттуда его прочитает любой внедрённый скрипт (XSS). После перезагрузки
 * страницы сессия восстанавливается через refresh-cookie (см. sessionActions).
 */

type TStoreState = TSessionState & {
  accessToken?: string
  accessTokenExpiresAt?: number
}

let state: TStoreState = { status: 'loading' }
const listeners = new Set<() => void>()

function emit(next: TStoreState) {
  state = next
  listeners.forEach((listener) => listener())
}

export function subscribeSession(listener: () => void): () => void {
  listeners.add(listener)

  return () => listeners.delete(listener)
}

export function getSessionState(): TSessionState {
  return state
}

export function getAccessToken():
  | { token: string; expiresAt: number }
  | undefined {
  if (!state.accessToken || state.accessTokenExpiresAt === undefined) {
    return undefined
  }

  return { token: state.accessToken, expiresAt: state.accessTokenExpiresAt }
}

export function applyAuthResult(result: TAuthResult) {
  emit({
    status: 'authenticated',
    user: result.user,
    accessToken: result.accessToken,
    accessTokenExpiresAt: result.accessTokenExpiresAt,
  })
}

export function resetSession() {
  emit({ status: 'anonymous' })
}

/** Текущая сессия для компонентов: статус и пользователь, без токена. */
export function useSession(): TSessionState {
  return useSyncExternalStore(subscribeSession, getSessionState)
}
