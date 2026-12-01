import { useCallback, useEffect, useState } from 'react'
import { FiClipboard, FiRefreshCw, FiSearch } from 'react-icons/fi'
import AdminSubnav from '../../components/AdminSubnav.jsx'
import LiveStatusPill from '../../components/LiveStatusPill.jsx'
import OrderTicketCard from '../../components/OrderTicketCard.jsx'
import { useRealtime } from '../../context/RealtimeContext.jsx'
import orderApi from '../../services/orderApi.js'
import getApiError from '../../utils/getApiError.js'

const currency = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })

const adminTabs = [
  { value: 'active', label: 'Active' },
  { value: '', label: 'All orders' },
  { value: 'Pending', label: 'Pending' },
  { value: 'Accepted', label: 'Accepted' },
  { value: 'Preparing', label: 'Preparing' },
  { value: 'Ready', label: 'Ready' },
  { value: 'Served', label: 'Served' },
  { value: 'Collected', label: 'Collected' },
  { value: 'Cancelled', label: 'Cancelled' },
]

export default function AdminOrdersPage() {
  const { subscribe } = useRealtime()
  const [orders, setOrders] = useState([])
  const [summary, setSummary] = useState(null)
  const [statusFilter, setStatusFilter] = useState('active')
  const [orderType, setOrderType] = useState('')
  const [search, setSearch] = useState('')
  const [autoRefresh, setAutoRefresh] = useState(true)
  const [lastSyncedAt, setLastSyncedAt] = useState(null)
  const [isLoading, setIsLoading] = useState(true)
  const [busyOrderId, setBusyOrderId] = useState('')
  const [message, setMessage] = useState({ kind: '', text: '' })

  const load = useCallback(async (silent = false) => {
    if (!silent) setIsLoading(true)
    try {
      const [ordersResult, summaryResult] = await Promise.all([
        orderApi.listOperational({
          status: statusFilter || undefined,
          orderType: orderType || undefined,
          search: search.trim() || undefined,
          sort: statusFilter === 'active' ? 'oldest' : 'newest',
          limit: 150,
        }),
        orderApi.summary(),
      ])
      setOrders(ordersResult.data)
      setSummary(summaryResult.data)
      setLastSyncedAt(new Date())
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to load orders.') })
    } finally {
      setIsLoading(false)
    }
  }, [statusFilter, orderType, search])

  useEffect(() => {
    load(false)
  }, [load])

  useEffect(() => {
    const unsubCreated = subscribe('OrderCreated', () => load(true))
    const unsubStatus = subscribe('OrderStatusChanged', () => load(true))
    const unsubQueue = subscribe('QueueUpdated', () => load(true))
    const unsubStats = subscribe('DashboardStatsChanged', () => load(true))
    const unsubReconnected = subscribe('Reconnected', () => load(true))
    return () => {
      unsubCreated()
      unsubStatus()
      unsubQueue()
      unsubStats()
      unsubReconnected()
    }
  }, [subscribe, load])

  useEffect(() => {
    if (!autoRefresh) return undefined
    const timer = window.setInterval(() => load(true), 20000)
    return () => window.clearInterval(timer)
  }, [autoRefresh, load])

  const handleUpdateStatus = async (order, nextStatus) => {
    setBusyOrderId(order.orderId)
    setMessage({ kind: '', text: '' })
    try {
      await orderApi.updateStatus(order.orderId, nextStatus)
      setMessage({ kind: 'success', text: `Order ${order.orderNumber} updated to ${nextStatus}.` })
      await load(true)
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to update order status.') })
    } finally {
      setBusyOrderId('')
    }
  }

  const handleUpdatePayment = async (order, nextPaymentStatus) => {
    if (nextPaymentStatus === 'Refunded' && !window.confirm(`Mark payment for ${order.orderNumber} as refunded?`)) {
      return
    }
    setBusyOrderId(order.orderId)
    setMessage({ kind: '', text: '' })
    try {
      await orderApi.updatePaymentStatus(order.orderId, nextPaymentStatus)
      setMessage({ kind: 'success', text: `Payment for ${order.orderNumber} marked as ${nextPaymentStatus}.` })
      await load(true)
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to update payment status.') })
    } finally {
      setBusyOrderId('')
    }
  }

  const handleCancel = async (order) => {
    if (!window.confirm(`Cancel pending order ${order.orderNumber}?`)) return
    setBusyOrderId(order.orderId)
    setMessage({ kind: '', text: '' })
    try {
      await orderApi.cancel(order.orderId)
      setMessage({ kind: 'success', text: `Order ${order.orderNumber} has been cancelled.` })
      await load(true)
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to cancel order.') })
    } finally {
      setBusyOrderId('')
    }
  }

  return (
    <section className="ops-page">
      <AdminSubnav />

      <div className="ops-heading">
        <div>
          <span className="eyebrow">Administration</span>
          <h1>Order operations</h1>
          <p>Monitor live orders across kitchen and pickup counter, advance statuses, and record counter payments.</p>
        </div>
        <div className="ops-heading-actions">
          <LiveStatusPill />
          <label className="auto-refresh-toggle">
            <input
              type="checkbox"
              checked={autoRefresh}
              onChange={(event) => setAutoRefresh(event.target.checked)}
            />
            <span>Fallback poll</span>
          </label>
          <button className="button button-secondary" type="button" onClick={() => load(false)} disabled={isLoading}>
            <FiRefreshCw aria-hidden="true" /> Refresh
          </button>
        </div>
      </div>

      {summary && (
        <div className="kpi-grid kpi-grid-5">
          <button type="button" className={`kpi-card ${statusFilter === 'active' ? 'is-active' : ''}`} onClick={() => setStatusFilter('active')}>
            <span>Active queue</span>
            <strong>{summary.activeCount}</strong>
            <small>{summary.pendingCount} pending · {summary.readyCount} ready</small>
          </button>
          <button type="button" className={`kpi-card ${statusFilter === 'completed' ? 'is-active' : ''}`} onClick={() => setStatusFilter('completed')}>
            <span>Completed today</span>
            <strong>{(summary.servedTodayCount ?? 0) + summary.collectedTodayCount}</strong>
            <small>{summary.servedTodayCount ?? 0} served · {summary.collectedTodayCount} collected</small>
          </button>
          <button type="button" className={`kpi-card ${statusFilter === '' ? 'is-active' : ''}`} onClick={() => setStatusFilter('')}>
            <span>Total orders</span>
            <strong>{summary.totalOrdersCount}</strong>
            <small>All time</small>
          </button>
          <div className="kpi-card kpi-card-static">
            <span>Today&apos;s order value</span>
            <strong>{currency.format(summary.todayRevenue ?? 0)}</strong>
            <small>Non-cancelled (UTC day)</small>
          </div>
          <div className="kpi-card kpi-card-static">
            <span>Paid revenue</span>
            <strong>{currency.format(summary.paidRevenueTotal ?? 0)}</strong>
            <small>Settled payments</small>
          </div>
        </div>
      )}

      <div className="ops-toolbar">
        <div className="status-tabs" role="tablist" aria-label="Order status filter">
          {adminTabs.map((tab) => (
            <button
              key={tab.value || 'all'}
              type="button"
              role="tab"
              aria-selected={statusFilter === tab.value}
              className={`status-tab ${statusFilter === tab.value ? 'is-active' : ''}`}
              onClick={() => setStatusFilter(tab.value)}
            >
              {tab.label}
            </button>
          ))}
        </div>

        <div className="ops-filters">
          <label className="search-field">
            <FiSearch aria-hidden="true" />
            <input
              type="search"
              placeholder="Order #, customer name, or email"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              aria-label="Search all orders"
            />
          </label>
          <select
            value={orderType}
            onChange={(event) => setOrderType(event.target.value)}
            aria-label="Filter by order type"
          >
            <option value="">All order types</option>
            <option value="DineIn">Dine-in</option>
            <option value="Takeaway">Takeaway</option>
            <option value="PreOrder">Pre-order</option>
          </select>
        </div>
      </div>

      {lastSyncedAt && (
        <p className="sync-caption">
          Last synced at {lastSyncedAt.toLocaleTimeString('en-IN', { hour: '2-digit', minute: '2-digit', second: '2-digit' })}
        </p>
      )}

      {message.text && (
        <div className={`page-message page-message-${message.kind}`} role={message.kind === 'error' ? 'alert' : 'status'}>
          {message.text}
        </div>
      )}

      {isLoading && orders.length === 0 ? (
        <div className="menu-loading">Loading orders…</div>
      ) : orders.length === 0 ? (
        <div className="menu-empty">
          <FiClipboard aria-hidden="true" />
          <h2>No orders match this view</h2>
          <p>Switch status filters or wait for new customer orders to arrive.</p>
        </div>
      ) : (
        <div className="ticket-grid">
          {orders.map((order) => (
            <OrderTicketCard
              key={order.orderId}
              order={order}
              mode="admin"
              busyOrderId={busyOrderId}
              onUpdateStatus={handleUpdateStatus}
              onUpdatePayment={handleUpdatePayment}
              onCancel={handleCancel}
            />
          ))}
        </div>
      )}
    </section>
  )
}
