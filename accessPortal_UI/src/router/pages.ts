import { lazy } from "react"

// Auth
export const LoginPage = lazy(() =>
  import("@/pages/common/LoginPage").then((m) => ({ default: m.LoginPage }))
)
export const RootRedirect = lazy(() =>
  import("@/pages/common/RootRedirect").then((m) => ({ default: m.RootRedirect }))
)

// Operator Group
export const DashboardPage = lazy(() =>
  import("@/pages/Dashboard").then((m) => ({ default: m.Dashboard }))
)

// Fallback Utilities
export const UnauthorizedPage = lazy(() =>
  import("@/pages/common/UnauthorizedPage").then((m) => ({
    default: m.UnauthorizedPage,
  }))
)
