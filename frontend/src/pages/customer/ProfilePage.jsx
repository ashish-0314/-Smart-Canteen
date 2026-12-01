import { FiMail, FiPhone, FiShield } from 'react-icons/fi'
import { useAuth } from '../../context/AuthContext.jsx'
import { Link } from 'react-router-dom'

export default function ProfilePage() {
  const { user } = useAuth()
  return (
    <section className="profile-page">
      <div className="section-heading"><span className="eyebrow">Your account</span><h1>Hello, {user.fullName.split(' ')[0]}.</h1><p>Your ordering activity and preferences will live here as each module is enabled.</p></div>
      <article className="profile-card">
        <div className="avatar" aria-hidden="true">{user.fullName.slice(0, 1).toUpperCase()}</div>
        <div><h2>{user.fullName}</h2><span className="role-pill">{user.role}</span></div>
        <dl>
          <div><dt><FiMail /> Email</dt><dd>{user.email}</dd></div>
          <div><dt><FiPhone /> Phone</dt><dd>{user.phoneNumber || 'Not provided'}</dd></div>
          <div><dt><FiShield /> Account ID</dt><dd>{user.userId}</dd></div>
        </dl>
      </article>
      <div className="profile-actions">
        {user.role === 'Admin' && (
          <>
            <Link className="button button-primary" to="/admin/orders">Open order operations</Link>
            <Link className="button button-secondary" to="/admin/menu">Manage menu</Link>
            <Link className="button button-secondary" to="/admin/users">Staff &amp; users</Link>
          </>
        )}
        {user.role === 'KitchenStaff' && (
          <Link className="button button-primary" to="/kitchen">Open kitchen board</Link>
        )}
        {user.role === 'CanteenStaff' && (
          <Link className="button button-primary" to="/staff">Open pickup counter</Link>
        )}
        {(user.role === 'Customer' || user.role === 'Admin') && (
          <Link className={`button ${user.role === 'Customer' ? 'button-primary' : 'button-secondary'}`} to="/account/orders">View my orders</Link>
        )}
        <Link className="button button-secondary" to="/menu">Browse the menu</Link>
      </div>
    </section>
  )
}
