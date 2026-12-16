import { isAxiosError } from 'axios'

/** Сервер недоступен или ответил 5xx: запрос имеет смысл повторить позже */
export function isTemporaryError(error: unknown): boolean {
  if (!isAxiosError(error)) return false

  return !error.response || error.response.status >= 500
}
