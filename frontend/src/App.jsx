import { Route, Routes } from 'react-router-dom'
import AppShell from './layouts/AppShell.jsx'
import HomePage from './pages/HomePage.jsx'
import NotFoundPage from './pages/NotFoundPage.jsx'
import LoginPage from './pages/auth/LoginPage.jsx'
import RegisterPage from './pages/auth/RegisterPage.jsx'
import ProfilePage from './pages/customer/ProfilePage.jsx'
import ForbiddenPage from './pages/ForbiddenPage.jsx'
import MenuPage from './pages/MenuPage.jsx'
import AdminAnalyticsPage from './pages/admin/AdminAnalyticsPage.jsx'
import AdminMenuPage from './pages/admin/AdminMenuPage.jsx'
import AdminOrdersPage from './pages/admin/AdminOrdersPage.jsx'
import AdminTablesPage from './pages/admin/AdminTablesPage.jsx'
import AdminUsersPage from './pages/admin/AdminUsersPage.jsx'
import KitchenDashboardPage from './pages/kitchen/KitchenDashboardPage.jsx'
import StaffDashboardPage from './pages/staff/StaffDashboardPage.jsx'
import TableEntryPage from './pages/TableEntryPage.jsx'
import CartPage from './pages/CartPage.jsx'
import CheckoutPage from './pages/CheckoutPage.jsx'
import NotificationsPage from './pages/customer/NotificationsPage.jsx'
import OrdersPage from './pages/customer/OrdersPage.jsx'
import OrderTrackingPage from './pages/customer/OrderTrackingPage.jsx'
import ProtectedRoute from './routes/ProtectedRoute.jsx'

export default function App() {
  return (
    <Routes>
      <Route element={<AppShell />}>
        <Route index element={<HomePage />} />
        <Route path="menu" element={<MenuPage />} />
        <Route path="table/:token" element={<TableEntryPage />} />
        <Route path="cart" element={<CartPage />} />
        <Route path="checkout" element={<CheckoutPage />} />
        <Route path="orders/:orderId/track" element={<OrderTrackingPage />} />
        <Route path="login" element={<LoginPage />} />
        <Route path="register" element={<RegisterPage />} />
        <Route path="forbidden" element={<ForbiddenPage />} />
        <Route element={<ProtectedRoute />}>
          <Route path="account" element={<ProfilePage />} />
          <Route path="account/notifications" element={<NotificationsPage />} />
        </Route>
        <Route element={<ProtectedRoute allowedRoles={['Customer', 'Admin']} />}>
          <Route path="account/orders" element={<OrdersPage />} />
        </Route>
        <Route element={<ProtectedRoute allowedRoles={['KitchenStaff', 'Admin']} />}>
          <Route path="kitchen" element={<KitchenDashboardPage />} />
        </Route>
        <Route element={<ProtectedRoute allowedRoles={['CanteenStaff', 'Admin']} />}>
          <Route path="staff" element={<StaffDashboardPage />} />
        </Route>
        <Route element={<ProtectedRoute allowedRoles={['Admin']} />}>
          <Route path="admin/orders" element={<AdminOrdersPage />} />
          <Route path="admin/analytics" element={<AdminAnalyticsPage />} />
          <Route path="admin/menu" element={<AdminMenuPage />} />
          <Route path="admin/tables" element={<AdminTablesPage />} />
          <Route path="admin/users" element={<AdminUsersPage />} />
        </Route>
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}
