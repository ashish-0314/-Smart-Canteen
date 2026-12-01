import { useEffect, useState } from 'react'
import { NavLink, Outlet } from 'react-router-dom'
import { FiBell, FiLogOut, FiShoppingBag, FiShoppingCart, FiUser } from 'react-icons/fi'
import { useAuth } from '../context/AuthContext.jsx'
import { useCart } from '../context/CartContext.jsx'
import { useRealtime } from '../context/RealtimeContext.jsx'
import notificationApi from '../services/notificationApi.js'

export default function AppShell() {
  const { user, logout } = useAuth()
  const { itemCount } = useCart()
  const { subscribe } = useRealtime()
  const [unreadCount, setUnreadCount] = useState(0)

  useEffect(() => {
    if (!user) {
      setUnreadCount(0)
      return undefined
    }
    let active = true
    const refreshUnread = () => {
      notificationApi.list()
        .then(({ data }) => active && setUnreadCount(data.unreadCount || 0))
        .catch(() => {})
    }
    refreshUnread()
    const unsubNotif = subscribe('NotificationReceived', refreshUnread)
    const unsubStatus = subscribe('OrderStatusChanged', refreshUnread)
    return () => {
      active = false
      unsubNotif()
      unsubStatus()
    }
  }, [user, subscribe])

  return (
    <div className="app-shell">
      <header className="site-header">
        <NavLink to="/" className="brand" aria-label="Smart Canteen home">
          <span className="brand-mark"><FiShoppingBag aria-hidden="true" /></span>
          <span>Smart Canteen</span>
        </NavLink>
        <nav aria-label="Primary navigation">
          <NavLink to="/menu">Menu</NavLink>
          {(!user || user.role === 'Customer' || user.role === 'Admin') && (
            <NavLink to="/cart" className="nav-icon"><FiShoppingCart aria-hidden="true" /> Cart{itemCount > 0 && <span className="cart-count">{itemCount}</span>}</NavLink>
          )}
          {!user && <NavLink to="/#how-it-works">How it works</NavLink>}
          {user ? (
            <>
              {user.role === 'Admin' && <NavLink to="/admin/orders">Operations</NavLink>}
              {user.role === 'KitchenStaff' && <NavLink to="/kitchen">Kitchen board</NavLink>}
              {user.role === 'CanteenStaff' && <NavLink to="/staff">Pickup counter</NavLink>}
              {(user.role === 'Customer' || user.role === 'Admin') && <NavLink to="/account/orders">My orders</NavLink>}
              <NavLink to="/account/notifications" className="nav-icon" aria-label="Notifications">
                <FiBell aria-hidden="true" />
                {unreadCount > 0 && <span className="cart-count">{unreadCount}</span>}
              </NavLink>
              <NavLink to="/account" className="nav-icon"><FiUser aria-hidden="true" /> {user.fullName}</NavLink>
              <button className="nav-button" type="button" onClick={logout}><FiLogOut aria-hidden="true" /> Log out</button>
            </>
          ) : (
            <NavLink to="/login">Log in</NavLink>
          )}
        </nav>
      </header>
      <main>
        <Outlet />
      </main>
      <footer>
        <span>Smart Canteen</span>
        <span>Order ahead. Skip the queue.</span>
      </footer>
    </div>
  )
}
