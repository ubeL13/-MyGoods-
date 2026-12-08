import { isUserRole } from '@/shared/config/roles'

import type { TAuthResult, TLoginValues } from '../model/session.types'

import type { TAuthResponseDto, TLoginRequestDto } from './auth.dto'

export function mapLoginValues(values: TLoginValues): TLoginRequestDto {
  return {
    email: values.email.trim().toLowerCase(),
    password: values.password,
  }
}

export function mapAuthResponseDto(dto: TAuthResponseDto): TAuthResult {
  const expiresAt = Date.parse(dto.accessTokenExpiresAt)

  // Неизвестная роль или битая дата — не пускаем, а не угадываем
  if (!isUserRole(dto.user.role) || Number.isNaN(expiresAt)) {
    throw new Error('Некорректный ответ сервера авторизации.')
  }

  return {
    accessToken: dto.accessToken,
    accessTokenExpiresAt: expiresAt,
    user: {
      id: dto.user.id,
      email: dto.user.email,
      fullName: dto.user.fullName,
      role: dto.user.role,
    },
  }
}
