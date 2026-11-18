import { Link } from 'react-router-dom'

export default function ForbiddenPage() {
  return <section className="empty-page"><span className="eyebrow">Access denied</span><h1>This area is not assigned to your role.</h1><p>Your account is signed in, but it does not have permission to view this page.</p><Link className="button button-primary" to="/">Return home</Link></section>
}
