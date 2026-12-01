import { NavLink } from 'react-router-dom'
import { FiClipboard, FiCoffee, FiGrid, FiPackage, FiUsers } from 'react-icons/fi'

export default function AdminSubnav() {
  return (
    <nav className="workspace-subnav" aria-label="Operations navigation">
      <NavLink to="/admin/orders"><FiClipboard aria-hidden="true" /> Orders</NavLink>
      <NavLink to="/kitchen"><FiCoffee aria-hidden="true" /> Kitchen</NavLink>
      <NavLink to="/staff"><FiPackage aria-hidden="true" /> Pickup counter</NavLink>
      <NavLink to="/admin/menu"><FiGrid aria-hidden="true" /> Menu</NavLink>
      <NavLink to="/admin/users"><FiUsers aria-hidden="true" /> Staff &amp; users</NavLink>
    </nav>
  )
}
