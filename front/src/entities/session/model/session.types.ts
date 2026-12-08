import type { TUserRole } from '@/shared/config/roles'

export type TSessionUser = {
  id: string
  login: string
  fullName: string
  role: TUserRole
}

/** Ответ на вход и на обновление сессии */
export type TAuthResult = {
  accessToken: string
  /** Момент истечения access-токена, мс с 1970 года */
  accessTokenExpiresAt: number
  user: TSessionUser
}

export type TLoginValues = {
  login: string
  password: string
}

export type TSessionStatus =
  /** Приложение только открылось и пробует восстановить сессию */
  'loading' | 'authenticated' | 'anonymous'

export type TSessionState = {
  status: TSessionStatus
  user?: TSessionUser
}
