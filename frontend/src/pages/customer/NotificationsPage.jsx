import { useCallback, useEffect, useState } from 'react'
import { FiBell, FiCheck, FiCheckCircle, FiRefreshCw } from 'react-icons/fi'
import { Link } from 'react-router-dom'
import { useRealtime } from '../../context/RealtimeContext.jsx'
import notificationApi from '../../services/notificationApi.js'
import getApiError from '../../utils/getApiError.js'

const dateTime = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeStyle: 'short' })

export default function NotificationsPage() {
  const { subscribe } = useRealtime()
  const [items, setItems] = useState([])
  const [unreadCount, setUnreadCount] = useState(0)
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  const load = useCallback((silent = false) => {
    if (!silent) setIsLoading(true)
    setError('')
    notificationApi.list()
      .then(({ data }) => {
        setItems(data.items)
        setUnreadCount(data.unreadCount)
      })
      .catch((requestError) => setError(getApiError(requestError, 'Unable to load notifications.')))
      .finally(() => setIsLoading(false))
  }, [])

  useEffect(() => {
    load(false)
  }, [load])

  useEffect(() => {
    const unsub = subscribe('NotificationReceived', () => load(true))
    return unsub
  }, [subscribe, load])

  const markRead = async (notificationId) => {
    try {
      await notificationApi.markRead(notificationId)
      load(true)
    } catch (requestError) {
      setError(getApiError(requestError, 'Unable to update notification.'))
    }
  }

  const markAllRead = async () => {
    setBusy(true)
    try {
      await notificationApi.markAllRead()
      load(true)
    } catch (requestError) {
      setError(getApiError(requestError, 'Unable to mark notifications read.'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="order-page">
      <div className="orders-heading">
        <div>
          <span className="eyebrow">Your account</span>
          <h1>Notifications</h1>
          <p>{unreadCount > 0 ? `${unreadCount} unread update${unreadCount === 1 ? '' : 's'}.` : 'All caught up on your orders.'}</p>
        </div>
        <div className="ops-heading-actions">
          {unreadCount > 0 && (
            <button className="button button-secondary" type="button" onClick={markAllRead} disabled={busy}>
              <FiCheckCircle aria-hidden="true" /> Mark all read
            </button>
          )}
          <button className="button button-secondary" type="button" onClick={() => load(false)} disabled={isLoading}>
            <FiRefreshCw aria-hidden="true" /> Refresh
          </button>
        </div>
      </div>

      {error && <div className="page-message page-message-error" role="alert">{error}</div>}

      {isLoading ? (
        <div className="menu-loading">Loading notifications…</div>
      ) : items.length === 0 ? (
        <div className="menu-empty">
          <FiBell aria-hidden="true" />
          <h2>No notifications yet</h2>
          <p>Order confirmations, status updates, and payment receipts will appear here.</p>
          <Link className="button button-primary" to="/menu">Browse the menu</Link>
        </div>
      ) : (
        <div className="orders-list">
          {items.map((item) => (
            <article className={`notification-row ${item.isRead ? '' : 'is-unread'}`} key={item.notificationId}>
              <div>
                <p className="notification-message">{item.message}</p>
                <span className="muted">{dateTime.format(new Date(item.createdAt))}</span>
              </div>
              <div className="notification-actions">
                <Link className="text-link" to={`/orders/${item.orderId}/track`}>Track order</Link>
                {!item.isRead && (
                  <button className="button button-secondary button-compact" type="button" onClick={() => markRead(item.notificationId)}>
                    <FiCheck aria-hidden="true" /> Mark read
                  </button>
                )}
              </div>
            </article>
          ))}
        </div>
      )}
    </section>
  )
}
