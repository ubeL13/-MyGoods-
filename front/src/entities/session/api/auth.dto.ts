// Контракт /api/v1/auth/* (16.2–16.3). Подробно: Контракт_API_вход_и_роли.md

export type TLoginRequestDto = {
  login: string
  password: string
}

export type TUserDto = {
  id: string
  login: string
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
