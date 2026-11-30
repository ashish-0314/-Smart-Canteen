import { Route, Routes } from 'react-router-dom'
import AppShell from './layouts/AppShell.jsx'
import HomePage from './pages/HomePage.jsx'
import NotFoundPage from './pages/NotFoundPage.jsx'
import LoginPage from './pages/auth/LoginPage.jsx'
import RegisterPage from './pages/auth/RegisterPage.jsx'
import ProfilePage from './pages/customer/ProfilePage.jsx'
import ForbiddenPage from './pages/ForbiddenPage.jsx'
import MenuPage from './pages/MenuPage.jsx'
import AdminMenuPage from './pages/admin/AdminMenuPage.jsx'
import CartPage from './pages/CartPage.jsx'
import CheckoutPage from './pages/CheckoutPage.jsx'
import OrdersPage from './pages/customer/OrdersPage.jsx'
import OrderTrackingPage from './pages/customer/OrderTrackingPage.jsx'
import ProtectedRoute from './routes/ProtectedRoute.jsx'

export default function App() {
  return (
    <Routes>
      <Route element={<AppShell />}>
        <Route index element={<HomePage />} />
        <Route path="menu" element={<MenuPage />} />
        <Route path="cart" element={<CartPage />} />
        <Route path="login" element={<LoginPage />} />
        <Route path="register" element={<RegisterPage />} />
        <Route path="forbidden" element={<ForbiddenPage />} />
        <Route element={<ProtectedRoute />}>
          <Route path="account" element={<ProfilePage />} />
          <Route path="account/orders" element={<OrdersPage />} />
          <Route path="checkout" element={<CheckoutPage />} />
          <Route path="orders/:orderId/track" element={<OrderTrackingPage />} />
        </Route>
        <Route element={<ProtectedRoute allowedRoles={['Admin']} />}>
          <Route path="admin/menu" element={<AdminMenuPage />} />
        </Route>
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}
