import { NavLink, Outlet } from 'react-router-dom'
import { FiLogOut, FiShoppingBag, FiUser } from 'react-icons/fi'
import { useAuth } from '../context/AuthContext.jsx'

export default function AppShell() {
  const { user, logout } = useAuth()

  return (
    <div className="app-shell">
      <header className="site-header">
        <NavLink to="/" className="brand" aria-label="Smart Canteen home">
          <span className="brand-mark"><FiShoppingBag aria-hidden="true" /></span>
          <span>Smart Canteen</span>
        </NavLink>
        <nav aria-label="Primary navigation">
          <NavLink to="/menu">Menu</NavLink>
          <NavLink to="/#how-it-works">How it works</NavLink>
          {user ? (
            <>
              {user.role === 'Admin' && <NavLink to="/admin/menu">Manage menu</NavLink>}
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
