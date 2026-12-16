const ADMIN = '/admin' as const

export const ADMIN_ROUTE_PREFIX = 'admin' as const

export const APP_ROUTES = {
  home: '/',
  login: '/login',
  products: `${ADMIN}/products`,
  productDetail: (productId: string | number) =>
    `${ADMIN}/products/${productId}`,
  productCreate: `${ADMIN}/products/create`,
  productEdit: (productId: string | number) =>
    `${ADMIN}/products/${productId}/edit`,
  categories: `${ADMIN}/categories`,
  orders: `${ADMIN}/orders`,
  customers: `${ADMIN}/customers`,
  customerDetail: (customerId: string) => `${ADMIN}/customers/${customerId}`,
  warehouse: `${ADMIN}/warehouse`,
  suppliers: `${ADMIN}/suppliers`,
  writeOffs: `${ADMIN}/write-offs`,
  writeOffDetail: (writeOffId: string) => `${ADMIN}/write-offs/${writeOffId}`,
  inventories: `${ADMIN}/inventories`,
  inventoryDetail: (inventoryId: string) =>
    `${ADMIN}/inventories/${inventoryId}`,
  analytics: `${ADMIN}/analytics`,
  employees: `${ADMIN}/employees`,
  supplies: `${ADMIN}/supplies`,
  supplyCreate: `${ADMIN}/supplies/create`,
  supplyDetail: (supplyId: string) => `${ADMIN}/supplies/${supplyId}`,
  orderDetail: (orderId: string) => `${ADMIN}/orders/${orderId}`,
  orderCreate: `${ADMIN}/orders/create`,
} as const

export const ROUTE_SEGMENTS = {
  login: 'login',
  products: 'products',
  productDetail: 'products/:productId',
  productCreate: 'products/create',
  productEdit: 'products/:productId/edit',
  categories: 'categories',
  orders: 'orders',
  customers: 'customers',
  customerDetail: 'customers/:customerId',
  warehouse: 'warehouse',
  suppliers: 'suppliers',
  writeOffs: 'write-offs',
  writeOffDetail: 'write-offs/:writeOffId',
  inventories: 'inventories',
  inventoryDetail: 'inventories/:inventoryId',
  analytics: 'analytics',
  employees: 'employees',
  supplies: 'supplies',
  supplyCreate: 'supplies/create',
  supplyDetail: 'supplies/:supplyId',
  orderDetail: 'orders/:orderId',
  orderCreate: 'orders/create',
} as const

export const ROUTE_ROOT = '/' as const
