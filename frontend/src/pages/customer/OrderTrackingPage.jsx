import { useCallback, useEffect, useState } from 'react'
import { FiClock, FiHash, FiMapPin, FiRefreshCw } from 'react-icons/fi'
import { Link, Navigate, useLocation, useParams } from 'react-router-dom'
import LiveStatusPill from '../../components/LiveStatusPill.jsx'
import MockPaymentPanel from '../../components/MockPaymentPanel.jsx'
import { useAuth } from '../../context/AuthContext.jsx'
import { useRealtime } from '../../context/RealtimeContext.jsx'
import orderApi from '../../services/orderApi.js'
import queueApi from '../../services/queueApi.js'
import getApiError from '../../utils/getApiError.js'
import { getGuestOrderToken } from '../../utils/guestOrders.js'

const currency = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })
const dateTime = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeStyle: 'short' })
const pickupSteps = ['Pending', 'Accepted', 'Preparing', 'Ready', 'Collected']
const dineInSteps = ['Pending', 'Accepted', 'Preparing', 'Ready', 'Served']

export default function OrderTrackingPage() {
  const { orderId } = useParams()
  const location = useLocation()
  const { user, isInitializing } = useAuth()
  const { subscribe, joinGuestOrder } = useRealtime()
  const guestToken = getGuestOrderToken(orderId)
  const hasGuestAccess = Boolean(guestToken)
  const [order, setOrder] = useState(location.state?.order || null)
  const [queueInfo, setQueueInfo] = useState(null)
  const [isLoading, setIsLoading] = useState(!order)
  const [error, setError] = useState('')
  const [isCancelling, setIsCancelling] = useState(false)

  const loadQueue = useCallback(async (orderType) => {
    if (!user || orderType === 'DineIn') {
      setQueueInfo(null)
      return
    }
    try {
      const { data } = await queueApi.byOrder(orderId)
      setQueueInfo(data)
    } catch {
      setQueueInfo(null)
    }
  }, [orderId, user])

  const load = useCallback((silent = false) => {
    if (!silent) setIsLoading(true)
    setError('')
    orderApi.get(orderId)
      .then(({ data }) => {
        setOrder(data)
        loadQueue(data.orderType)
      })
      .catch((requestError) => setError(getApiError(requestError, 'Unable to load this order.')))
      .finally(() => setIsLoading(false))
  }, [orderId, loadQueue])

  useEffect(() => {
    if (isInitializing || (!user && !hasGuestAccess)) return
    if (!order) load(false)
    else loadQueue(order.orderType)
  }, [orderId, isInitializing, user, hasGuestAccess])

  useEffect(() => {
    if (guestToken) {
      joinGuestOrder(orderId, guestToken)
    }
  }, [orderId, guestToken, joinGuestOrder])

  useEffect(() => {
    const unsubStatus = subscribe('OrderStatusChanged', (payload) => {
      if (!payload?.orderId || payload.orderId === orderId) {
        load(true)
      }
    })
    const unsubQueue = subscribe('QueueUpdated', () => {
      if (order && order.orderType !== 'DineIn') {
        loadQueue(order.orderType)
      }
    })
    const unsubReconnected = subscribe('Reconnected', () => load(true))
    return () => {
      unsubStatus()
      unsubQueue()
      unsubReconnected()
    }
  }, [subscribe, orderId, order, load, loadQueue])

  useEffect(() => {
    if (!order || order.orderStatus === 'Collected' || order.orderStatus === 'Served' || order.orderStatus === 'Cancelled') {
      return undefined
    }
    const timer = window.setInterval(() => load(true), 20000)
    return () => window.clearInterval(timer)
  }, [order?.orderStatus, load])

  if (isInitializing) return <div className="route-loading" role="status">Restoring your session…</div>
  if (!user && !hasGuestAccess) return <Navigate to="/login" replace state={{ from: location }} />

  const cancel = async () => {
    if (!window.confirm('Cancel this pending order?')) return
    setIsCancelling(true)
    setError('')
    try {
      const { data } = await orderApi.cancel(orderId)
      setOrder(data)
      loadQueue(data.orderType)
    } catch (requestError) {
      setError(getApiError(requestError, 'Unable to cancel this order.'))
    } finally {
      setIsCancelling(false)
    }
  }

  if (isLoading && !order) return <div className="route-loading">Loading order…</div>

  const isDineIn = order?.orderType === 'DineIn'
  const steps = isDineIn ? dineInSteps : pickupSteps
  const currentStep = order ? steps.indexOf(order.orderStatus) : -1

  return (
    <section className="order-page tracking-page">
      {location.state?.justPlaced && (
        <div className="page-message page-message-success">
          {isDineIn
            ? `Order placed for Table ${order?.tableNumber}. Stay seated — staff will serve your food once ready.`
            : `Order placed successfully.${order?.queueToken ? ` Your pickup queue token is ${order.queueToken}.` : ''}`}
        </div>
      )}
      {error && <div className="page-message page-message-error" role="alert">{error}</div>}
      {order && (
        <>
          <div className="tracking-heading">
            <div>
              <span className="eyebrow">{isDineIn ? `Dine-in · Table ${order.tableNumber}` : 'Live order'}</span>
              <h1>{order.orderNumber}</h1>
              <p>
                {order.orderType === 'PreOrder' ? 'Pre-order' : isDineIn ? `Dine-in (Table ${order.tableNumber})` : 'Takeaway'}
                {' · '}Placed {dateTime.format(new Date(order.createdAt))}
              </p>
            </div>
            <div className="tracking-heading-right">
              <LiveStatusPill />
              <span className={`status-badge status-${order.orderStatus.toLowerCase()}`}>{order.orderStatus}</span>
            </div>
          </div>

          {!isDineIn && queueInfo && queueInfo.queueStatus !== 'Completed' && queueInfo.queueStatus !== 'Cancelled' && (
            <div className={`queue-card queue-card-${queueInfo.queueStatus.toLowerCase()}`}>
              <div className="queue-card-token">
                <span className="eyebrow">Virtual pickup queue</span>
                <strong>{queueInfo.queueToken}</strong>
              </div>
              <div className="queue-card-metrics">
                {queueInfo.queueStatus === 'Ready' ? (
                  <div className="queue-ready-callout">
                    <strong>Ready for pickup!</strong>
                    <span>Show token {queueInfo.queueToken} at the pickup counter now.</span>
                  </div>
                ) : (
                  <>
                    <div>
                      <span>Queue position</span>
                      <strong>#{queueInfo.position}</strong>
                    </div>
                    <div>
                      <span>Orders ahead</span>
                      <strong>{queueInfo.ordersAhead}</strong>
                    </div>
                    <div>
                      <span>Est. wait</span>
                      <strong>~{queueInfo.estimatedWaitMinutes} min</strong>
                    </div>
                  </>
                )}
              </div>
            </div>
          )}

          {order.orderStatus !== 'Cancelled' && (
            <div className="status-track">
              {steps.map((step, index) => (
                <div className={index <= currentStep ? 'is-complete' : ''} key={step}>
                  <span>{index + 1}</span>
                  <strong>{step}</strong>
                </div>
              ))}
            </div>
          )}

          <div className="tracking-layout">
            <div className="tracking-card">
              <h2>Items</h2>
              {order.items.map((item) => (
                <div className="tracking-item" key={item.orderItemId}>
                  <div>
                    <strong>{item.quantity} × {item.foodItemName}</strong>
                    {item.customization && <span>{item.customization}</span>}
                  </div>
                  <strong>{currency.format(item.subtotal)}</strong>
                </div>
              ))}
            </div>

            <aside className="tracking-card tracking-details">
              <h2>{isDineIn ? 'Table service details' : 'Collection details'}</h2>
              <dl>
                {order.queueToken && (
                  <div><dt>Queue token</dt><dd><FiHash /> {order.queueToken}</dd></div>
                )}
                {isDineIn && order.tableNumber && (
                  <div><dt>Table</dt><dd><FiMapPin /> Table {order.tableNumber}</dd></div>
                )}
                {order.guestName && (
                  <div><dt>Guest</dt><dd>{order.guestName}</dd></div>
                )}
                <div><dt>Estimated ready</dt><dd><FiClock /> {dateTime.format(new Date(order.estimatedReadyAt))}</dd></div>
                {order.pickupTime && (
                  <div><dt>Pickup time</dt><dd>{dateTime.format(new Date(order.pickupTime))}</dd></div>
                )}
                <div><dt>Payment</dt><dd>{order.paymentMethod === 'MockOnline' ? 'Online (Mock)' : 'Pay at counter'} · {order.paymentStatus}</dd></div>
                <div><dt>Total</dt><dd>{currency.format(order.totalAmount)}</dd></div>
              </dl>
              {order.customerNote && <p><strong>Order note:</strong> {order.customerNote}</p>}
              <MockPaymentPanel order={order} onPaymentUpdated={() => load(true)} />
            </aside>
          </div>

          <div className="tracking-actions">
            <button className="button button-secondary" type="button" onClick={() => load(false)} disabled={isLoading}>
              <FiRefreshCw /> Refresh status
            </button>
            {order.orderStatus === 'Pending' && (
              <button className="text-button danger-link" type="button" onClick={cancel} disabled={isCancelling}>
                {isCancelling ? 'Cancelling…' : 'Cancel order'}
              </button>
            )}
            {user ? (
              <Link className="text-link" to="/account/orders">View all orders</Link>
            ) : (
              <Link className="text-link" to="/menu">Order more items</Link>
            )}
          </div>
        </>
      )}
    </section>
  )
}
