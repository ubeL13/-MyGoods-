import type { FormRule } from 'antd'

export const PASSWORD_MAX_LENGTH = 200

/** Те же ограничения, что проверяет бэкенд */
export const PASSWORD_RULES: FormRule[] = [
  { required: true, whitespace: true, message: 'Укажите пароль' },
  { min: 8, message: 'Не короче 8 символов' },
]
