export const API_V1_PREFIX = '/api/v1' as const

const v1 = (path: string) => `${API_V1_PREFIX}${path}`

export const API_ENDPOINTS = {
  auth: {
    login: v1('/auth/login'),
    refresh: v1('/auth/refresh'),
    logout: v1('/auth/logout'),
  },
  products: {
    list: v1('/products'),
    byId: (productId: number | string) => v1(`/products/${productId}`),
    active: (productId: number | string) => v1(`/products/${productId}/active`),
  },
  categories: {
    list: v1('/categories'),
    byId: (categoryId: number | string) => v1(`/categories/${categoryId}`),
  },
  orders: {
    list: v1('/orders'),
    byId: (orderId: string) => v1(`/orders/${orderId}`),
    status: (orderId: string) => v1(`/orders/${orderId}/status`),
  },
  suppliers: {
    list: v1('/suppliers'),
    byId: (supplierId: string) => v1(`/suppliers/${supplierId}`),
    active: (supplierId: string) => v1(`/suppliers/${supplierId}/active`),
  },
  supplies: {
    list: v1('/supplies'),
    byId: (supplyId: string) => v1(`/supplies/${supplyId}`),
    receive: (supplyId: string) => v1(`/supplies/${supplyId}/receive`),
    cancel: (supplyId: string) => v1(`/supplies/${supplyId}/cancel`),
  },
  writeOffs: {
    list: v1('/write-offs'),
    byId: (writeOffId: string) => v1(`/write-offs/${writeOffId}`),
    approve: (writeOffId: string) => v1(`/write-offs/${writeOffId}/approve`),
    reject: (writeOffId: string) => v1(`/write-offs/${writeOffId}/reject`),
  },
  inventories: {
    list: v1('/inventories'),
    byId: (inventoryId: string) => v1(`/inventories/${inventoryId}`),
    items: (inventoryId: string) => v1(`/inventories/${inventoryId}/items`),
    complete: (inventoryId: string) =>
      v1(`/inventories/${inventoryId}/complete`),
    cancel: (inventoryId: string) => v1(`/inventories/${inventoryId}/cancel`),
  },
  analytics: {
    movements: v1('/analytics/warehouse/movements'),
  },
  employees: {
    list: v1('/employees'),
    byId: (employeeId: string) => v1(`/employees/${employeeId}`),
    active: (employeeId: string) => v1(`/employees/${employeeId}/active`),
    password: (employeeId: string) => v1(`/employees/${employeeId}/password`),
  },
  customers: {
    list: v1('/customers'),
    byId: (customerId: string) => v1(`/customers/${customerId}`),
  },
} as const
