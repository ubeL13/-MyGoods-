import { AxiosError, AxiosHeaders } from 'axios'

import type { TAuthResponseDto, TLoginRequestDto, TUserDto } from './auth.dto'

/**
 * Мок входа (16.5) до появления бэкенда 16.2–16.3.
 *
 * Тестовые учётки (только для мока, в настоящей базе их нет):
 *   admin       / Admin-2026!       — администратор
 *   manager     / Manager-2026!     — менеджер
 *   storekeeper / Storekeeper-2026! — кладовщик
 *
 * Настоящий бэкенд кладёт refresh-токен в httpOnly-cookie, которую JS не видит.
 * Мок так не умеет, поэтому хранит «cookie» в localStorage. Это допустимо
 * только здесь: в коде приложения токены в localStorage не попадают.
 */

const ACCESS_TOKEN_TTL_MS = 15 * 60 * 1000
const REFRESH_TOKEN_TTL_MS = 7 * 24 * 60 * 60 * 1000
const MAX_FAILED_ATTEMPTS = 5
const LOCKOUT_MS = 5 * 60 * 1000
const MOCK_COOKIE_KEY = 'mygoods:mock-refresh-cookie'

type TMockAccount = TUserDto & { password: string }

const ACCOUNTS: TMockAccount[] = [
  {
    id: '16160000-0000-0000-0000-000000000001',
    login: 'admin',
    fullName: 'Анна Администратор',
    role: 'Admin',
    password: 'Admin-2026!',
  },
  {
    id: '16160000-0000-0000-0000-000000000002',
    login: 'manager',
    fullName: 'Максим Менеджер',
    role: 'Manager',
    password: 'Manager-2026!',
  },
  {
    id: '16160000-0000-0000-0000-000000000003',
    login: 'storekeeper',
    fullName: 'Кира Кладовщик',
    role: 'Storekeeper',
    password: 'Storekeeper-2026!',
  },
]

type TMockRefreshCookie = {
  token: string
  userId: string
  expiresAt: number
}

const failedAttempts = new Map<string, { count: number; lockedUntil: number }>()

function mockApiError(
  status: number,
  title: string,
  errors?: Record<string, string[]>,
): AxiosError {
  return new AxiosError(
    title,
    status >= 500 ? AxiosError.ERR_BAD_RESPONSE : AxiosError.ERR_BAD_REQUEST,
    undefined,
    undefined,
    {
      status,
      statusText: title,
      data: errors ? { title, errors } : { title },
      headers: {},
      config: { headers: new AxiosHeaders() },
    },
  )
}

function withDelay<T>(getValue: () => T): Promise<T> {
  return new Promise((resolve, reject) => {
    setTimeout(() => {
      try {
        resolve(getValue())
      } catch (error) {
        reject(error)
      }
    }, 400)
  })
}

function randomToken(): string {
  const bytes = crypto.getRandomValues(new Uint8Array(32))

  return Array.from(bytes, (byte) => byte.toString(16).padStart(2, '0')).join(
    '',
  )
}

function readCookie(): TMockRefreshCookie | undefined {
  const raw = localStorage.getItem(MOCK_COOKIE_KEY)
  if (!raw) return undefined

  try {
    return JSON.parse(raw) as TMockRefreshCookie
  } catch {
    return undefined
  }
}

function issueTokens(account: TMockAccount): TAuthResponseDto {
  const now = Date.now()
  const cookie: TMockRefreshCookie = {
    token: randomToken(),
    userId: account.id,
    expiresAt: now + REFRESH_TOKEN_TTL_MS,
  }
  localStorage.setItem(MOCK_COOKIE_KEY, JSON.stringify(cookie))

  return {
    accessToken: `mock.${randomToken()}`,
    accessTokenExpiresAt: new Date(now + ACCESS_TOKEN_TTL_MS).toISOString(),
    user: {
      id: account.id,
      login: account.login,
      fullName: account.fullName,
      role: account.role,
    },
  }
}

export function loginMock(body: TLoginRequestDto): Promise<TAuthResponseDto> {
  return withDelay(() => {
    if (!body.login || !body.password) {
      throw mockApiError(400, 'One or more validation errors occurred.', {
        ...(body.login ? {} : { login: ['Укажите логин.'] }),
        ...(body.password ? {} : { password: ['Укажите пароль.'] }),
      })
    }

    // Логин сравниваем без учёта регистра, как бэкенд
    const loginKey = body.login.toLowerCase()
    const attempts = failedAttempts.get(loginKey)
    if (attempts && attempts.lockedUntil > Date.now()) {
      throw mockApiError(
        429,
        'Слишком много неудачных попыток входа. Попробуйте через несколько минут.',
      )
    }

    const account = ACCOUNTS.find(
      (item) => item.login.toLowerCase() === loginKey,
    )
    if (!account || account.password !== body.password) {
      const count = (attempts?.count ?? 0) + 1
      failedAttempts.set(loginKey, {
        count: count >= MAX_FAILED_ATTEMPTS ? 0 : count,
        lockedUntil: count >= MAX_FAILED_ATTEMPTS ? Date.now() + LOCKOUT_MS : 0,
      })
      // Одинаковый ответ для неизвестного логина и неверного пароля
      throw mockApiError(401, 'Неверный логин или пароль.')
    }

    failedAttempts.delete(loginKey)

    return issueTokens(account)
  })
}

export function refreshMock(): Promise<TAuthResponseDto> {
  return withDelay(() => {
    const cookie = readCookie()
    const account = ACCOUNTS.find((item) => item.id === cookie?.userId)

    if (!cookie || !account || cookie.expiresAt <= Date.now()) {
      localStorage.removeItem(MOCK_COOKIE_KEY)
      throw mockApiError(401, 'Сессия истекла. Войдите снова.')
    }

    // Ротация: старый refresh-токен заменяется новым
    return issueTokens(account)
  })
}

export function logoutMock(): Promise<void> {
  return withDelay(() => {
    localStorage.removeItem(MOCK_COOKIE_KEY)
  })
}
