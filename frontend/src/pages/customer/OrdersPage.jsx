import { useEffect, useState } from 'react'
import { FiClock, FiRefreshCw } from 'react-icons/fi'
import { Link } from 'react-router-dom'
import orderApi from '../../services/orderApi.js'
import getApiError from '../../utils/getApiError.js'

const currency = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })
const dateTime = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeStyle: 'short' })

export default function OrdersPage() {
  const [orders, setOrders] = useState([])
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')

  const load = () => {
    setIsLoading(true)
    setError('')
    orderApi.mine()
      .then(({ data }) => setOrders(data))
      .catch((requestError) => setError(getApiError(requestError, 'Unable to load your orders.')))
      .finally(() => setIsLoading(false))
  }

  useEffect(load, [])

  return (
    <section className="order-page">
      <div className="orders-heading"><div><span className="eyebrow">Your account</span><h1>Order history</h1><p>Track current orders and review everything you have placed.</p></div><button className="button button-secondary" type="button" onClick={load} disabled={isLoading}><FiRefreshCw /> Refresh</button></div>
      {error && <div className="page-message page-message-error" role="alert">{error}</div>}
      {isLoading ? <div className="menu-loading">Loading your orders…</div> : orders.length === 0 ? <div className="menu-empty"><FiClock /><h2>No orders yet</h2><p>Your first order will appear here.</p><Link className="button button-primary" to="/menu">Browse the menu</Link></div> : (
        <div className="orders-list">{orders.map((order) => <Link className="order-row" key={order.orderId} to={`/orders/${order.orderId}/track`}><div><div className="ticket-badges"><span className={`status-pill status-${order.orderStatus.toLowerCase()}`}>{order.orderStatus}</span>{order.tableNumber && <span className="table-pill">Table {order.tableNumber}</span>}</div><h2>{order.orderNumber}</h2><p>{dateTime.format(new Date(order.createdAt))} · {order.orderType === 'PreOrder' ? 'Pre-order' : order.orderType === 'DineIn' ? 'Dine-in' : 'Takeaway'}</p></div><div><strong>{currency.format(order.totalAmount)}</strong><span>{order.items.reduce((sum, item) => sum + item.quantity, 0)} items</span></div></Link>)}</div>
      )}
    </section>
  )
}
