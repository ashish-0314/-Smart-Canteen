import { NavLink } from 'react-router-dom'
import { FiBarChart2, FiClipboard, FiCoffee, FiGrid, FiMaximize, FiPackage, FiUsers } from 'react-icons/fi'

export default function AdminSubnav() {
  return (
    <nav className="workspace-subnav" aria-label="Operations navigation">
      <NavLink to="/admin/orders"><FiClipboard aria-hidden="true" /> Orders</NavLink>
      <NavLink to="/admin/analytics"><FiBarChart2 aria-hidden="true" /> Analytics</NavLink>
      <NavLink to="/kitchen"><FiCoffee aria-hidden="true" /> Kitchen</NavLink>
      <NavLink to="/staff"><FiPackage aria-hidden="true" /> Counter &amp; tables</NavLink>
      <NavLink to="/admin/menu"><FiGrid aria-hidden="true" /> Menu</NavLink>
      <NavLink to="/admin/tables"><FiMaximize aria-hidden="true" /> Tables &amp; QR</NavLink>
      <NavLink to="/admin/users"><FiUsers aria-hidden="true" /> Staff &amp; users</NavLink>
    </nav>
  )
}
