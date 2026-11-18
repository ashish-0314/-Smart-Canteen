import { useEffect, useState } from 'react'
import { FiClock, FiMapPin, FiSmartphone } from 'react-icons/fi'
import { Link } from 'react-router-dom'
import systemApi from '../services/systemApi.js'

const journeys = [
  { icon: FiClock, title: 'Pre-order', text: 'Choose a pickup time and arrive when your food is ready.' },
  { icon: FiMapPin, title: 'Order at your table', text: 'Scan the secure table QR and order from your seat.' },
  { icon: FiSmartphone, title: 'Take away', text: 'Join the virtual queue and track preparation live.' },
]

export default function HomePage() {
  const [apiState, setApiState] = useState({ kind: 'loading', message: 'Checking service…' })

  useEffect(() => {
    let active = true
    systemApi.getStatus()
      .then(({ data }) => active && setApiState({ kind: 'ready', message: data.status }))
      .catch(() => active && setApiState({ kind: 'offline', message: 'API unavailable' }))
    return () => { active = false }
  }, [])

  return (
    <>
      <section className="hero">
        <div className="hero-copy">
          <span className="eyebrow">Campus food, without the wait</span>
          <h1>Your break is for eating, not standing in line.</h1>
          <p>Pre-order before class, scan at your table, or collect a takeaway—all with live status updates.</p>
          <div className="hero-actions">
            <Link className="button button-primary" to="/register">Create your account</Link>
            <a className="button button-secondary" href="#how-it-works">See how it works</a>
          </div>
          <div className={`service-state service-state-${apiState.kind}`} aria-live="polite">
            <span aria-hidden="true" /> API: {apiState.message}
          </div>
        </div>
        <div className="hero-panel" aria-label="Live order example">
          <div className="order-topline">
            <span>Order #SC-2048</span>
            <span className="order-badge">Preparing</span>
          </div>
          <div className="queue-number">2</div>
          <strong>orders ahead of you</strong>
          <p>Estimated ready time: 12:40 PM</p>
          <div className="progress-track"><span /></div>
          <div className="progress-labels"><span>Accepted</span><span>Preparing</span><span>Ready</span></div>
        </div>
      </section>

      <section className="journeys" id="how-it-works">
        <div className="section-heading">
          <span className="eyebrow">Three simple ways to order</span>
          <h2>Built around your day</h2>
        </div>
        <div className="journey-grid">
          {journeys.map(({ icon: Icon, title, text }, index) => (
            <article className="journey-card" key={title}>
              <div className="journey-icon"><Icon aria-hidden="true" /></div>
              <span className="step">0{index + 1}</span>
              <h3>{title}</h3>
              <p>{text}</p>
            </article>
          ))}
        </div>
      </section>
    </>
  )
}
