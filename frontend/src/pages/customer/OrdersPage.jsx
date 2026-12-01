import { useCallback, useEffect, useState } from 'react'
import { FiClock, FiRefreshCw } from 'react-icons/fi'
import { Link } from 'react-router-dom'
import LiveStatusPill from '../../components/LiveStatusPill.jsx'
import { useRealtime } from '../../context/RealtimeContext.jsx'
import orderApi from '../../services/orderApi.js'
import queueApi from '../../services/queueApi.js'
import getApiError from '../../utils/getApiError.js'

const currency = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })
const dateTime = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeStyle: 'short' })

export default function OrdersPage() {
  const { subscribe } = useRealtime()
  const [orders, setOrders] = useState([])
  const [myQueue, setMyQueue] = useState([])
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')

  const load = useCallback((silent = false) => {
    if (!silent) setIsLoading(true)
    setError('')
    Promise.all([orderApi.mine(), queueApi.myPosition()])
      .then(([ordersRes, queueRes]) => {
        setOrders(ordersRes.data)
        setMyQueue(queueRes.data)
      })
      .catch((requestError) => setError(getApiError(requestError, 'Unable to load your orders.')))
      .finally(() => setIsLoading(false))
  }, [])

  useEffect(() => {
    load(false)
  }, [load])

  useEffect(() => {
    const unsubStatus = subscribe('OrderStatusChanged', () => load(true))
    const unsubQueue = subscribe('QueueUpdated', () => load(true))
    const unsubReconnected = subscribe('Reconnected', () => load(true))
    return () => {
      unsubStatus()
      unsubQueue()
      unsubReconnected()
    }
  }, [subscribe, load])

  return (
    <section className="order-page">
      <div className="orders-heading">
        <div>
          <span className="eyebrow">Your account</span>
          <h1>Order history</h1>
          <p>Track current orders, live pickup queue positions, and past orders.</p>
        </div>
        <div className="ops-heading-actions">
          <LiveStatusPill />
          <button className="button button-secondary" type="button" onClick={() => load(false)} disabled={isLoading}>
            <FiRefreshCw /> Refresh
          </button>
        </div>
      </div>

      {myQueue.length > 0 && (
        <div className="queue-strip" aria-label="Your active pickup queue positions">
          <div className="queue-strip-head">
            <span className="eyebrow">Your active pickup queue</span>
            <span>Updates live</span>
          </div>
          <div className="queue-strip-tokens">
            {myQueue.map((entry) => (
              <Link
                to={`/orders/${entry.orderId}/track`}
                className={`queue-chip queue-chip-${entry.queueStatus.toLowerCase()}`}
                key={entry.orderId}
              >
                <strong>{entry.queueToken}</strong>
                <span>
                  {entry.queueStatus === 'Ready'
                    ? 'Ready at counter!'
                    : `#${entry.position} · ${entry.ordersAhead} ahead · ~${entry.estimatedWaitMinutes}m`}
                </span>
                <small>{entry.orderNumber}</small>
              </Link>
            ))}
          </div>
        </div>
      )}

      {error && <div className="page-message page-message-error" role="alert">{error}</div>}
      {isLoading ? (
        <div className="menu-loading">Loading your orders…</div>
      ) : orders.length === 0 ? (
        <div className="menu-empty">
          <FiClock />
          <h2>No orders yet</h2>
          <p>Your first order will appear here.</p>
          <Link className="button button-primary" to="/menu">Browse the menu</Link>
        </div>
      ) : (
        <div className="orders-list">
          {orders.map((order) => (
            <Link className="order-row" key={order.orderId} to={`/orders/${order.orderId}/track`}>
              <div>
                <div className="ticket-badges">
                  <span className={`status-pill status-${order.orderStatus.toLowerCase()}`}>{order.orderStatus}</span>
                  {order.tableNumber && <span className="table-pill">Table {order.tableNumber}</span>}
                  {order.queueToken && <span className="queue-pill">{order.queueToken}</span>}
                </div>
                <h2>{order.orderNumber}</h2>
                <p>
                  {dateTime.format(new Date(order.createdAt))} ·{' '}
                  {order.orderType === 'PreOrder' ? 'Pre-order' : order.orderType === 'DineIn' ? 'Dine-in' : 'Takeaway'}
                </p>
              </div>
              <div>
                <strong>{currency.format(order.totalAmount)}</strong>
                <span>{order.items.reduce((sum, item) => sum + item.quantity, 0)} items</span>
              </div>
            </Link>
          ))}
        </div>
      )}
    </section>
  )
}
