import { lazy } from 'react'

export const ProductsPageLazy = lazy(() =>
  import('@/pages/admin/products').then((module) => ({
    default: module.ProductsPage,
  })),
)

export const ProductDetailPageLazy = lazy(() =>
  import('@/pages/admin/product-detail').then((module) => ({
    default: module.ProductDetailPage,
  })),
)

export const ProductCreatePageLazy = lazy(() =>
  import('@/pages/admin/product-create').then((module) => ({
    default: module.ProductCreatePage,
  })),
)

export const ProductEditPageLazy = lazy(() =>
  import('@/pages/admin/product-edit').then((module) => ({
    default: module.ProductEditPage,
  })),
)

export const CategoriesPageLazy = lazy(() =>
  import('@/pages/admin/categories').then((module) => ({
    default: module.CategoriesPage,
  })),
)

export const OrdersPageLazy = lazy(() =>
  import('@/pages/admin/orders').then((module) => ({
    default: module.OrdersPage,
  })),
)

export const OrderDetailPageLazy = lazy(() =>
  import('@/pages/admin/order-detail').then((module) => ({
    default: module.OrderDetailPage,
  })),
)

export const OrderCreatePageLazy = lazy(() =>
  import('@/pages/admin/order-create').then((module) => ({
    default: module.OrderCreatePage,
  })),
)

export const WarehousePageLazy = lazy(() =>
  import('@/pages/admin/warehouse').then((module) => ({
    default: module.WarehousePage,
  })),
)

export const SuppliersPageLazy = lazy(() =>
  import('@/pages/admin/suppliers').then((module) => ({
    default: module.SuppliersPage,
  })),
)

export const SuppliesPageLazy = lazy(() =>
  import('@/pages/admin/supplies').then((module) => ({
    default: module.SuppliesPage,
  })),
)

export const SupplyCreatePageLazy = lazy(() =>
  import('@/pages/admin/supply-create').then((module) => ({
    default: module.SupplyCreatePage,
  })),
)

export const SupplyDetailPageLazy = lazy(() =>
  import('@/pages/admin/supply-detail').then((module) => ({
    default: module.SupplyDetailPage,
  })),
)

export const CustomersPageLazy = lazy(() =>
  import('@/pages/admin/customers').then((module) => ({
    default: module.CustomersPage,
  })),
)

export const CustomerDetailPageLazy = lazy(() =>
  import('@/pages/admin/customer-detail').then((module) => ({
    default: module.CustomerDetailPage,
  })),
)

export const WriteOffsPageLazy = lazy(() =>
  import('@/pages/admin/write-offs').then((module) => ({
    default: module.WriteOffsPage,
  })),
)

export const WriteOffDetailPageLazy = lazy(() =>
  import('@/pages/admin/write-off-detail').then((module) => ({
    default: module.WriteOffDetailPage,
  })),
)

export const InventoriesPageLazy = lazy(() =>
  import('@/pages/admin/inventories').then((module) => ({
    default: module.InventoriesPage,
  })),
)

export const InventoryDetailPageLazy = lazy(() =>
  import('@/pages/admin/inventory-detail').then((module) => ({
    default: module.InventoryDetailPage,
  })),
)

export const AnalyticsPageLazy = lazy(() =>
  import('@/pages/admin/analytics').then((module) => ({
    default: module.AnalyticsPage,
  })),
)

export const EmployeesPageLazy = lazy(() =>
  import('@/pages/admin/employees').then((module) => ({
    default: module.EmployeesPage,
  })),
)

export const LoginPageLazy = lazy(() =>
  import('@/pages/login').then((module) => ({
    default: module.LoginPage,
  })),
)

export const NotFoundPageLazy = lazy(() =>
  import('@/pages/not-found').then((module) => ({
    default: module.NotFoundPage,
  })),
)
