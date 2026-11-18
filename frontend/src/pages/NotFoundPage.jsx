import { Link } from 'react-router-dom'

export default function NotFoundPage() {
  return (
    <section className="empty-page">
      <span className="eyebrow">404</span>
      <h1>That page is not on the menu.</h1>
      <p>The link may be outdated or the page may have moved.</p>
      <Link className="button button-primary" to="/">Back to home</Link>
    </section>
  )
}
