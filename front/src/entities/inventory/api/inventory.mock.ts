import { AxiosError, AxiosHeaders } from 'axios'

import { API_ENDPOINTS, apiClient } from '@/shared/api'

import type {
  TInventoriesPageDto,
  TInventoriesQueryDto,
  TInventoryCountDto,
  TInventoryDto,
  TInventoryItemDto,
  TInventoryListItemDto,
  TInventoryStartDto,
} from './inventory.dto'

/**
 * Моки API инвентаризации (13.4) до появления бэкенда 13.1–13.2.
 * Товары для новой инвентаризации берутся из настоящего API каталога,
 * но завершение инвентаризации остатки в базе НЕ меняет — только в памяти.
 */

const HOUR = 60 * 60 * 1000
const NOW = Date.UTC(2026, 10, 30, 12, 0)

const SEED_ITEMS: TInventoryItemDto[] = [
  ['TSH-001', 'Футболка хлопковая белая', 12, 2, 12],
  ['TSH-005', 'Лонгслив серый', 7, 0, 6],
  ['JKT-004', 'Парка утеплённая', 3, 1, 3],
  ['PHN-001', 'Смартфон Samsung Galaxy A55', 4, 0, 5],
].map(
  ([sku, productName, expectedQuantity, reserved, countedQuantity], index) => ({
    productId: `88888888-0000-0000-0000-${String(index + 1).padStart(12, '0')}`,
    sku: sku as string,
    productName: productName as string,
    expectedQuantity: expectedQuantity as number,
    reserved: reserved as number,
    countedQuantity: countedQuantity as number,
  }),
)

let inventories: TInventoryDto[] = [
  {
    id: '99999999-0000-0000-0000-000000000001',
    number: 1,
    status: 'Completed',
    comment: 'Плановая инвентаризация в конце месяца',
    createdBy: 'Мария Склад',
    createdAt: new Date(NOW - 50 * HOUR).toISOString(),
    completedAt: new Date(NOW - 46 * HOUR).toISOString(),
    items: SEED_ITEMS,
  },
]

function mockApiError(status: number, title: string): AxiosError {
  return new AxiosError(
    title,
    AxiosError.ERR_BAD_REQUEST,
    undefined,
    undefined,
    {
      status,
      statusText: title,
      data: { title },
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

function clone(inventory: TInventoryDto): TInventoryDto {
  return { ...inventory, items: inventory.items.map((item) => ({ ...item })) }
}

function findInventory(id: string): TInventoryDto {
  const inventory = inventories.find((item) => item.id === id)
  if (!inventory) throw mockApiError(404, 'Инвентаризация не найдена.')

  return inventory
}

function ensureInProgress(inventory: TInventoryDto) {
  if (inventory.status !== 'InProgress') {
    throw mockApiError(
      409,
      `Инвентаризация №${inventory.number} уже завершена или отменена.`,
    )
  }
}

function toListItem(inventory: TInventoryDto): TInventoryListItemDto {
  const counted = inventory.items.filter(
    (item) => item.countedQuantity !== null,
  )

  return {
    id: inventory.id,
    number: inventory.number,
    status: inventory.status,
    createdBy: inventory.createdBy,
    createdAt: inventory.createdAt,
    completedAt: inventory.completedAt,
    itemsCount: inventory.items.length,
    countedCount: counted.length,
    discrepancyCount: counted.filter(
      (item) => item.countedQuantity !== item.expectedQuantity,
    ).length,
  }
}

type TProductPageDto = {
  data: {
    id: string
    sku: string
    name: string
    categoryId: string
    isActive: boolean
    stock: { quantity: number; reserved: number } | null
  }[]
  meta: { totalPages: number }
}

type TCategoryNodeDto = { id: string; children: TCategoryNodeDto[] }

/** id категории и всех её подкатегорий; undefined — категории нет */
async function loadCategorySubtreeIds(
  categoryId: string,
): Promise<Set<string> | undefined> {
  const { data } = await apiClient.get<TCategoryNodeDto[]>(
    API_ENDPOINTS.categories.list,
  )

  const find = (nodes: TCategoryNodeDto[]): TCategoryNodeDto | undefined => {
    for (const node of nodes) {
      if (node.id === categoryId) return node
      const found = find(node.children)
      if (found) return found
    }

    return undefined
  }
  const collect = (node: TCategoryNodeDto, ids: Set<string>) => {
    ids.add(node.id)
    node.children.forEach((child) => collect(child, ids))

    return ids
  }

  const root = find(data)

  return root ? collect(root, new Set()) : undefined
}

async function loadAllProducts(): Promise<TProductPageDto['data']> {
  const products: TProductPageDto['data'] = []

  for (let page = 1; ; page += 1) {
    const { data } = await apiClient.get<TProductPageDto>(
      API_ENDPOINTS.products.list,
      { params: { page, limit: 100, sortBy: 'name' } },
    )
    products.push(...data.data)
    if (page >= data.meta.totalPages) return products
  }
}

export function getInventoriesMock(
  query: TInventoriesQueryDto,
): Promise<TInventoriesPageDto> {
  const found = inventories.filter(
    (item) => !query.status || item.status === query.status,
  )
  const start = (query.page - 1) * query.limit

  return withDelay(() => ({
    data: found.slice(start, start + query.limit).map(toListItem),
    meta: {
      page: query.page,
      limit: query.limit,
      total: found.length,
      totalPages: Math.ceil(found.length / query.limit),
    },
  }))
}

export function getInventoryByIdMock(id: string): Promise<TInventoryDto> {
  return withDelay(() => clone(findInventory(id)))
}

export async function startInventoryMock(
  dto: TInventoryStartDto,
): Promise<TInventoryDto> {
  const active = inventories.find((item) => item.status === 'InProgress')
  if (active) {
    throw mockApiError(
      409,
      `Уже идёт инвентаризация №${active.number} — завершите или отмените её.`,
    )
  }

  const categoryIds = await loadCategorySubtreeIds(dto.categoryId)
  if (!categoryIds) {
    throw mockApiError(400, 'Категория не найдена.')
  }

  const products = (await loadAllProducts()).filter(
    (product) => product.isActive && categoryIds.has(product.categoryId),
  )
  if (products.length === 0) {
    throw mockApiError(400, 'В этой категории нет товаров в продаже.')
  }

  return withDelay(() => {
    const inventory: TInventoryDto = {
      id: crypto.randomUUID(),
      number: Math.max(0, ...inventories.map((item) => item.number)) + 1,
      status: 'InProgress',
      comment: dto.comment,
      createdBy: dto.createdBy,
      createdAt: new Date().toISOString(),
      completedAt: null,
      items: products.map((product) => ({
        productId: product.id,
        sku: product.sku,
        productName: product.name,
        expectedQuantity: product.stock?.quantity ?? 0,
        reserved: product.stock?.reserved ?? 0,
        countedQuantity: null,
      })),
    }
    inventories = [inventory, ...inventories]

    return clone(inventory)
  })
}

export function saveInventoryCountMock(
  id: string,
  dto: TInventoryCountDto,
): Promise<TInventoryDto> {
  return withDelay(() => {
    const inventory = findInventory(id)
    ensureInProgress(inventory)

    for (const { productId, countedQuantity } of dto.items) {
      const item = inventory.items.find((row) => row.productId === productId)
      if (!item) {
        throw mockApiError(400, `Товара ${productId} нет в инвентаризации.`)
      }
      if (countedQuantity !== null && countedQuantity < 0) {
        throw mockApiError(400, 'Количество не может быть отрицательным.')
      }
      item.countedQuantity = countedQuantity
    }

    return clone(inventory)
  })
}

export function completeInventoryMock(id: string): Promise<TInventoryDto> {
  return withDelay(() => {
    const inventory = findInventory(id)
    ensureInProgress(inventory)

    const notCounted = inventory.items.filter(
      (item) => item.countedQuantity === null,
    )
    if (notCounted.length > 0) {
      throw mockApiError(
        400,
        `Не посчитано позиций: ${notCounted.length}. Укажите факт по каждому товару.`,
      )
    }

    const belowReserve = inventory.items.find(
      (item) => (item.countedQuantity ?? 0) < item.reserved,
    )
    if (belowReserve) {
      throw mockApiError(
        409,
        `«${belowReserve.productName}»: посчитано ${belowReserve.countedQuantity} шт., а в резерве под заказы ${belowReserve.reserved} шт. Сначала разберитесь с заказами.`,
      )
    }

    inventory.status = 'Completed'
    inventory.completedAt = new Date().toISOString()

    return clone(inventory)
  })
}

export function cancelInventoryMock(id: string): Promise<TInventoryDto> {
  return withDelay(() => {
    const inventory = findInventory(id)
    ensureInProgress(inventory)

    inventory.status = 'Cancelled'
    inventory.completedAt = new Date().toISOString()

    return clone(inventory)
  })
}
