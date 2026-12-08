/**
 * Адрес, куда вернуть пользователя после входа. Принимаем только
 * внутренние пути вида /admin/..., иначе ссылка вида
 * /login?returnUrl=https://evil.example увела бы на чужой сайт.
 */
export function getSafeReturnUrl(
  value: string | null | undefined,
): string | undefined {
  if (!value) return undefined
  if (!value.startsWith('/') || value.startsWith('//')) return undefined
  // Браузер читает \ как /, поэтому /\evil.example — тоже чужой сайт
  if (value.includes('\\')) return undefined

  try {
    const url = new URL(value, window.location.origin)
    if (url.origin !== window.location.origin) return undefined

    return `${url.pathname}${url.search}${url.hash}`
  } catch {
    return undefined
  }
}
