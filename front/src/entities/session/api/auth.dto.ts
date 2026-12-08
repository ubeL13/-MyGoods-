// Контракт /api/v1/auth/* (16.2–16.3). Подробно: Контракт_API_вход_и_роли.md

export type TLoginRequestDto = {
  email: string
  password: string
}

export type TUserDto = {
  id: string
  email: string
  fullName: string
  role: string
}

/** Ответ login и refresh. Refresh-токен приходит в httpOnly-cookie, не в теле. */
export type TAuthResponseDto = {
  accessToken: string
  /** ISO 8601, UTC */
  accessTokenExpiresAt: string
  user: TUserDto
}
