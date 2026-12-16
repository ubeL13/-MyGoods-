import type { ReactNode } from 'react'
import { createBrowserRouter, type RouteObject } from 'react-router-dom'

import { HomeRedirect, RequireAuth, RequireRole } from '@/app/router/guards'
import {
  AnalyticsPageLazy,
  CategoriesPageLazy,
  CustomerDetailPageLazy,
  CustomersPageLazy,
  EmployeesPageLazy,
  InventoriesPageLazy,
  InventoryDetailPageLazy,
  LoginPageLazy,
  NotFoundPageLazy,
  OrderCreatePageLazy,
  OrderDetailPageLazy,
  OrdersPageLazy,
  ProductCreatePageLazy,
  ProductDetailPageLazy,
  ProductEditPageLazy,
  ProductsPageLazy,
  SuppliersPageLazy,
  SuppliesPageLazy,
  SupplyCreatePageLazy,
  SupplyDetailPageLazy,
  WarehousePageLazy,
  WriteOffDetailPageLazy,
  WriteOffsPageLazy,
} from '@/app/router/lazyPages'
import { PageSuspense } from '@/app/router/PageSuspense'
import { AdminLayout } from '@/app/ui/AdminLayout'
import { Layout } from '@/app/ui/Layout'
import { ROUTE_ACCESS } from '@/shared/config/access'
import type { TUserRole } from '@/shared/config/roles'
import {
  ADMIN_ROUTE_PREFIX,
  ROUTE_ROOT,
  ROUTE_SEGMENTS,
} from '@/shared/config/routes'

/** Страница админки: ленивая загрузка + проверка роли */
function adminPage(
  path: string,
  page: ReactNode,
  allowedRoles: readonly TUserRole[],
): RouteObject {
  return {
    path,
    element: (
      <RequireRole allowedRoles={allowedRoles}>
        <PageSuspense>{page}</PageSuspense>
      </RequireRole>
    ),
  }
}

export const router = createBrowserRouter([
  {
    path: ROUTE_ROOT,
    element: <Layout />,
    children: [
      {
        path: ROUTE_SEGMENTS.login,
        element: (
          <PageSuspense>
            <LoginPageLazy />
          </PageSuspense>
        ),
      },
      {
        element: <RequireAuth />,
        children: [
          {
            index: true,
            element: <HomeRedirect />,
          },
          {
            path: ADMIN_ROUTE_PREFIX,
            element: <AdminLayout />,
            children: [
              {
                index: true,
                element: <HomeRedirect />,
              },
              adminPage(
                ROUTE_SEGMENTS.products,
                <ProductsPageLazy />,
                ROUTE_ACCESS.products,
              ),
              adminPage(
                ROUTE_SEGMENTS.productDetail,
                <ProductDetailPageLazy />,
                ROUTE_ACCESS.productDetail,
              ),
              adminPage(
                ROUTE_SEGMENTS.productCreate,
                <ProductCreatePageLazy />,
                ROUTE_ACCESS.productCreate,
              ),
              adminPage(
                ROUTE_SEGMENTS.productEdit,
                <ProductEditPageLazy />,
                ROUTE_ACCESS.productEdit,
              ),
              adminPage(
                ROUTE_SEGMENTS.categories,
                <CategoriesPageLazy />,
                ROUTE_ACCESS.categories,
              ),
              adminPage(
                ROUTE_SEGMENTS.supplies,
                <SuppliesPageLazy />,
                ROUTE_ACCESS.supplies,
              ),
              adminPage(
                ROUTE_SEGMENTS.supplyCreate,
                <SupplyCreatePageLazy />,
                ROUTE_ACCESS.supplyCreate,
              ),
              adminPage(
                ROUTE_SEGMENTS.supplyDetail,
                <SupplyDetailPageLazy />,
                ROUTE_ACCESS.supplyDetail,
              ),
              adminPage(
                ROUTE_SEGMENTS.writeOffs,
                <WriteOffsPageLazy />,
                ROUTE_ACCESS.writeOffs,
              ),
              adminPage(
                ROUTE_SEGMENTS.writeOffDetail,
                <WriteOffDetailPageLazy />,
                ROUTE_ACCESS.writeOffDetail,
              ),
              adminPage(
                ROUTE_SEGMENTS.inventories,
                <InventoriesPageLazy />,
                ROUTE_ACCESS.inventories,
              ),
              adminPage(
                ROUTE_SEGMENTS.inventoryDetail,
                <InventoryDetailPageLazy />,
                ROUTE_ACCESS.inventoryDetail,
              ),
              adminPage(
                ROUTE_SEGMENTS.analytics,
                <AnalyticsPageLazy />,
                ROUTE_ACCESS.analytics,
              ),
              adminPage(
                ROUTE_SEGMENTS.employees,
                <EmployeesPageLazy />,
                ROUTE_ACCESS.employees,
              ),
              adminPage(
                ROUTE_SEGMENTS.suppliers,
                <SuppliersPageLazy />,
                ROUTE_ACCESS.suppliers,
              ),
              adminPage(
                ROUTE_SEGMENTS.warehouse,
                <WarehousePageLazy />,
                ROUTE_ACCESS.warehouse,
              ),
              adminPage(
                ROUTE_SEGMENTS.customers,
                <CustomersPageLazy />,
                ROUTE_ACCESS.customers,
              ),
              adminPage(
                ROUTE_SEGMENTS.customerDetail,
                <CustomerDetailPageLazy />,
                ROUTE_ACCESS.customerDetail,
              ),
              adminPage(
                ROUTE_SEGMENTS.orders,
                <OrdersPageLazy />,
                ROUTE_ACCESS.orders,
              ),
              adminPage(
                ROUTE_SEGMENTS.orderDetail,
                <OrderDetailPageLazy />,
                ROUTE_ACCESS.orderDetail,
              ),
              adminPage(
                ROUTE_SEGMENTS.orderCreate,
                <OrderCreatePageLazy />,
                ROUTE_ACCESS.orderCreate,
              ),
            ],
          },
        ],
      },
      {
        path: '*',
        element: (
          <PageSuspense>
            <NotFoundPageLazy />
          </PageSuspense>
        ),
      },
    ],
  },
])
