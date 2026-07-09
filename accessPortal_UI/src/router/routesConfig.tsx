import RoleGuard from "@/components/RoleGuard"
import { useAuth } from "@/context/AuthContext"
import AppLayout from "@/layout/AppLayout"
import { AuthLayout } from "@/layout/AuthLayout"
import { UserRole } from "@/lib/constants"
import ErrorBoundary from "@/pages/common/ErrorBoundary"
import { ProtectedRoute } from "@/pages/common/ProtectedRoute"
import { Navigate, type RouteObject } from "react-router-dom"
import * as Pages from "./pages"
import { withSuspense } from "./withSuspense"

const HomeRedirect = () => {
  const { isAuthenticated } = useAuth()
  return <Navigate to={isAuthenticated ? "/dashboard" : "/login"} replace />
}

export const routesConfig: RouteObject[] = [
  {
    element: <ProtectedRoute />,
    errorElement: <ErrorBoundary />,
    children: [
      {
        element: <AppLayout />,
        errorElement: <ErrorBoundary />,
        children: [
          { index: true, element: <HomeRedirect /> },
          { path: "/unauthorized", element: withSuspense(Pages.UnauthorizedPage) },
          { path: "/dashboard", element: withSuspense(Pages.DashboardPage) },
          {
            element: <RoleGuard allowedRoles={[UserRole.Admin]} />,
            children: [],
          },
        ],
      },
    ],
  },
  {
    element: <AuthLayout />,
    children: [
      { path: "/login", element: withSuspense(Pages.LoginPage) },
    ],
  },
]
