import { useEffect, useState } from 'react'
import { FiAlertTriangle, FiMapPin } from 'react-icons/fi'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useTableSession } from '../context/TableSessionContext.jsx'
import tableApi from '../services/tableApi.js'
import getApiError from '../utils/getApiError.js'

export default function TableEntryPage() {
  const { token } = useParams()
  const navigate = useNavigate()
  const { setTableSession } = useTableSession()
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true
    setError('')
    tableApi.resolveQr(token)
      .then(({ data }) => {
        if (!active) return
        setTableSession(data)
        navigate('/menu', { replace: true, state: { tableJoined: data.tableNumber } })
      })
      .catch((requestError) => {
        if (!active) return
        setError(getApiError(requestError, 'This table QR code is invalid or no longer active.'))
      })
    return () => { active = false }
  }, [token, navigate, setTableSession])

  if (!error) {
    return (
      <section className="empty-page">
        <FiMapPin aria-hidden="true" style={{ fontSize: '2.4rem', color: 'var(--green)' }} />
        <span className="eyebrow">Table QR</span>
        <h1>Verifying your table…</h1>
        <p>Setting up your secure dine-in session so you can order right from your seat.</p>
      </section>
    )
  }

  return (
    <section className="empty-page">
      <FiAlertTriangle aria-hidden="true" style={{ fontSize: '2.4rem', color: '#9b3d35' }} />
      <span className="eyebrow">Table QR unavailable</span>
      <h1>We couldn&apos;t verify this table code.</h1>
      <p>{error}</p>
      <div className="hero-actions" style={{ justifyContent: 'center' }}>
        <Link className="button button-primary" to="/menu">Browse the menu</Link>
        <Link className="button button-secondary" to="/">Go home</Link>
      </div>
    </section>
  )
}
