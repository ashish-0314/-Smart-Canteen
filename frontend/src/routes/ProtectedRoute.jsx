import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '../context/AuthContext.jsx'

export default function ProtectedRoute({ allowedRoles }) {
  const { user, isInitializing } = useAuth()
  const location = useLocation()

  if (isInitializing) return <div className="route-loading" role="status">Restoring your session…</div>
  if (!user) return <Navigate to="/login" replace state={{ from: location }} />
  if (allowedRoles && !allowedRoles.includes(user.role)) return <Navigate to="/forbidden" replace />
  return <Outlet />
}
