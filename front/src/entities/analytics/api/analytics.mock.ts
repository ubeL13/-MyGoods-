import { AxiosError, AxiosHeaders } from 'axios'
import dayjs from 'dayjs'

import type {
  TMovementDayDto,
  TMovementsQueryDto,
  TMovementTotalsDto,
  TWarehouseMovementsDto,
} from './analytics.dto'

/**
 * Мок аналитики склада (15.3) до появления бэкенда 15.2.
 * Цифры выдуманные, но стабильные: один и тот же день всегда даёт
 * одни и те же значения. Будущие дни — без движений.
 * Правила проверки периода повторяют контракт.
 */

const MAX_PERIOD_DAYS = 92

const DATE_FORMAT = 'YYYY-MM-DD'

function mockValidationError(field: string, message: string): AxiosError {
  return new AxiosError(
    message,
    AxiosError.ERR_BAD_REQUEST,
    undefined,
    undefined,
    {
      status: 400,
      statusText: 'Bad Request',
      data: {
        title: 'One or more validation errors occurred.',
        errors: { [field]: [message] },
      },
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
    }, 300)
  })
}

/** Псевдослучайное число 0..1, одинаковое для одной и той же строки. */
function seeded(key: string): number {
  let hash = 2166136261
  for (let index = 0; index < key.length; index += 1) {
    hash ^= key.charCodeAt(index)
    hash = Math.imul(hash, 16777619)
  }

  return ((hash >>> 0) % 10000) / 10000
}

function mockDay(date: dayjs.Dayjs): TMovementDayDto {
  const key = date.format(DATE_FORMAT)
  const empty: TMovementDayDto = {
    date: key,
    receivedQuantity: 0,
    suppliesCount: 0,
    shippedQuantity: 0,
    ordersCount: 0,
    writtenOffQuantity: 0,
    writeOffsCount: 0,
  }

  if (date.isAfter(dayjs(), 'day')) return empty

  const isWeekend = date.day() === 0 || date.day() === 6
  const ordersCount = Math.floor(seeded(`o${key}`) * (isWeekend ? 3 : 7))
  const shippedQuantity =
    ordersCount === 0
      ? 0
      : ordersCount + Math.floor(seeded(`oq${key}`) * ordersCount * 2)

  // Поставки приходят не каждый день, зато крупными партиями
  const hasSupply = !isWeekend && seeded(`s${key}`) > 0.7
  const suppliesCount = hasSupply ? 1 + Math.floor(seeded(`sc${key}`) * 2) : 0
  const receivedQuantity = hasSupply
    ? suppliesCount * (10 + Math.floor(seeded(`sq${key}`) * 25))
    : 0

  const hasWriteOff = seeded(`w${key}`) > 0.85
  const writeOffsCount = hasWriteOff ? 1 : 0
  const writtenOffQuantity = hasWriteOff
    ? 1 + Math.floor(seeded(`wq${key}`) * 3)
    : 0

  return {
    date: key,
    receivedQuantity,
    suppliesCount,
    shippedQuantity,
    ordersCount,
    writtenOffQuantity,
    writeOffsCount,
  }
}

function sumDays(days: TMovementDayDto[]): TMovementTotalsDto {
  return days.reduce<TMovementTotalsDto>(
    (totals, day) => ({
      receivedQuantity: totals.receivedQuantity + day.receivedQuantity,
      suppliesCount: totals.suppliesCount + day.suppliesCount,
      shippedQuantity: totals.shippedQuantity + day.shippedQuantity,
      ordersCount: totals.ordersCount + day.ordersCount,
      writtenOffQuantity: totals.writtenOffQuantity + day.writtenOffQuantity,
      writeOffsCount: totals.writeOffsCount + day.writeOffsCount,
    }),
    {
      receivedQuantity: 0,
      suppliesCount: 0,
      shippedQuantity: 0,
      ordersCount: 0,
      writtenOffQuantity: 0,
      writeOffsCount: 0,
    },
  )
}

function parseDate(value: string, field: string): dayjs.Dayjs {
  const date = dayjs(value)
  if (
    !/^\d{4}-\d{2}-\d{2}$/.test(value) ||
    !date.isValid() ||
    date.format(DATE_FORMAT) !== value
  ) {
    throw mockValidationError(field, 'Укажите дату в формате ГГГГ-ММ-ДД.')
  }

  return date
}

export function getWarehouseMovementsMock(
  query: TMovementsQueryDto,
): Promise<TWarehouseMovementsDto> {
  return withDelay(() => {
    const from = parseDate(query.dateFrom, 'dateFrom')
    const to = parseDate(query.dateTo, 'dateTo')

    if (from.isAfter(to, 'day')) {
      throw mockValidationError(
        'dateFrom',
        'Дата начала периода не может быть позже даты окончания.',
      )
    }

    const length = to.diff(from, 'day') + 1
    if (length > MAX_PERIOD_DAYS) {
      throw mockValidationError(
        'dateTo',
        `Период не может быть длиннее ${MAX_PERIOD_DAYS} дней.`,
      )
    }

    const days = Array.from({ length }, (_, index) =>
      mockDay(from.add(index, 'day')),
    )

    return {
      dateFrom: from.format(DATE_FORMAT),
      dateTo: to.format(DATE_FORMAT),
      totals: sumDays(days),
      days,
    }
  })
}
