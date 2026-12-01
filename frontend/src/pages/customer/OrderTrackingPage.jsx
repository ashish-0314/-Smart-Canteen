import { useEffect, useState } from 'react'
import { FiClock, FiRefreshCw } from 'react-icons/fi'
import { Link, useLocation, useParams } from 'react-router-dom'
import orderApi from '../../services/orderApi.js'
import getApiError from '../../utils/getApiError.js'

const currency = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })
const dateTime = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeStyle: 'short' })
const steps = ['Pending', 'Accepted', 'Preparing', 'Ready', 'Collected']

export default function OrderTrackingPage() {
  const { orderId } = useParams()
  const location = useLocation()
  const [order, setOrder] = useState(location.state?.order || null)
  const [isLoading, setIsLoading] = useState(!order)
  const [error, setError] = useState('')
  const [isCancelling, setIsCancelling] = useState(false)

  const load = (silent = false) => {
    if (!silent) setIsLoading(true)
    setError('')
    orderApi.get(orderId)
      .then(({ data }) => setOrder(data))
      .catch((requestError) => setError(getApiError(requestError, 'Unable to load this order.')))
      .finally(() => setIsLoading(false))
  }

  useEffect(() => { if (!order) load(false) }, [orderId])

  useEffect(() => {
    if (!order || order.orderStatus === 'Collected' || order.orderStatus === 'Cancelled') return undefined
    const timer = window.setInterval(() => load(true), 10000)
    return () => window.clearInterval(timer)
  }, [order?.orderStatus, orderId])

  const cancel = async () => {
    if (!window.confirm('Cancel this pending order?')) return
    setIsCancelling(true)
    setError('')
    try {
      const { data } = await orderApi.cancel(orderId)
      setOrder(data)
    } catch (requestError) {
      setError(getApiError(requestError, 'Unable to cancel this order.'))
    } finally {
      setIsCancelling(false)
    }
  }

  if (isLoading && !order) return <div className="route-loading">Loading order…</div>

  const currentStep = order ? steps.indexOf(order.orderStatus) : -1
  return (
    <section className="order-page tracking-page">
      {location.state?.justPlaced && <div className="page-message page-message-success">Order placed successfully. Show this number when collecting your food.</div>}
      {error && <div className="page-message page-message-error" role="alert">{error}</div>}
      {order && <>
        <div className="tracking-heading"><div><span className="eyebrow">Live order</span><h1>{order.orderNumber}</h1><p>{order.orderType === 'PreOrder' ? 'Pre-order' : 'Takeaway'} · Placed {dateTime.format(new Date(order.createdAt))}</p></div><span className={`status-badge status-${order.orderStatus.toLowerCase()}`}>{order.orderStatus}</span></div>
        {order.orderStatus !== 'Cancelled' && <div className="status-track">{steps.map((step, index) => <div className={index <= currentStep ? 'is-complete' : ''} key={step}><span>{index + 1}</span><strong>{step}</strong></div>)}</div>}
        <div className="tracking-layout">
          <div className="tracking-card"><h2>Items</h2>{order.items.map((item) => <div className="tracking-item" key={item.orderItemId}><div><strong>{item.quantity} × {item.foodItemName}</strong>{item.customization && <span>{item.customization}</span>}</div><strong>{currency.format(item.subtotal)}</strong></div>)}</div>
          <aside className="tracking-card tracking-details"><h2>Collection details</h2><dl><div><dt>Estimated ready</dt><dd><FiClock /> {dateTime.format(new Date(order.estimatedReadyAt))}</dd></div>{order.pickupTime && <div><dt>Pickup time</dt><dd>{dateTime.format(new Date(order.pickupTime))}</dd></div>}<div><dt>Payment</dt><dd>Pay at counter · {order.paymentStatus}</dd></div><div><dt>Total</dt><dd>{currency.format(order.totalAmount)}</dd></div></dl>{order.customerNote && <p><strong>Order note:</strong> {order.customerNote}</p>}</aside>
        </div>
        <div className="tracking-actions"><button className="button button-secondary" type="button" onClick={() => load(false)} disabled={isLoading}><FiRefreshCw /> Refresh status</button>{order.orderStatus === 'Pending' && <button className="text-button danger-link" type="button" onClick={cancel} disabled={isCancelling}>{isCancelling ? 'Cancelling…' : 'Cancel order'}</button>}<Link className="text-link" to="/account/orders">View all orders</Link></div>
      </>}
    </section>
  )
}
