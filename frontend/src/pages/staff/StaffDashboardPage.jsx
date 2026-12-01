import { useCallback, useEffect, useState } from 'react'
import { FiCheckCircle, FiPackage, FiRefreshCw, FiSearch } from 'react-icons/fi'
import AdminSubnav from '../../components/AdminSubnav.jsx'
import OrderTicketCard from '../../components/OrderTicketCard.jsx'
import { useAuth } from '../../context/AuthContext.jsx'
import orderApi from '../../services/orderApi.js'
import getApiError from '../../utils/getApiError.js'

const counterTabs = [
  { value: 'Ready', label: 'Ready to serve / collect' },
  { value: 'kitchen', label: 'Coming up (Kitchen)' },
  { value: 'completed', label: 'Served & collected' },
]

export default function StaffDashboardPage() {
  const { user } = useAuth()
  const [orders, setOrders] = useState([])
  const [summary, setSummary] = useState(null)
  const [statusFilter, setStatusFilter] = useState('Ready')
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
          status: statusFilter,
          orderType: orderType || undefined,
          search: search.trim() || undefined,
          sort: statusFilter === 'completed' ? 'newest' : 'oldest',
          limit: 100,
        }),
        orderApi.summary(),
      ])
      setOrders(ordersResult.data)
      setSummary(summaryResult.data)
      setLastSyncedAt(new Date())
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to load pickup counter orders.') })
    } finally {
      setIsLoading(false)
    }
  }, [statusFilter, orderType, search])

  useEffect(() => {
    load(false)
  }, [load])

  useEffect(() => {
    if (!autoRefresh) return undefined
    const timer = window.setInterval(() => load(true), 10000)
    return () => window.clearInterval(timer)
  }, [autoRefresh, load])

  const handleUpdateStatus = async (order, nextStatus) => {
    if ((nextStatus === 'Collected' || nextStatus === 'Served') && order.paymentStatus === 'Pending') {
      const proceed = window.confirm(
        `Order ${order.orderNumber} is still marked as Payment Pending. Mark as ${nextStatus.toLowerCase()} anyway?`
      )
      if (!proceed) return
    }

    setBusyOrderId(order.orderId)
    setMessage({ kind: '', text: '' })
    try {
      await orderApi.updateStatus(order.orderId, nextStatus)
      setMessage({ kind: 'success', text: `Order ${order.orderNumber} marked as ${nextStatus}.` })
      await load(true)
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to update order status.') })
    } finally {
      setBusyOrderId('')
    }
  }

  const handleUpdatePayment = async (order, nextPaymentStatus) => {
    setBusyOrderId(order.orderId)
    setMessage({ kind: '', text: '' })
    try {
      await orderApi.updatePaymentStatus(order.orderId, nextPaymentStatus)
      setMessage({ kind: 'success', text: `Payment for ${order.orderNumber} recorded as ${nextPaymentStatus}.` })
      await load(true)
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to update payment status.') })
    } finally {
      setBusyOrderId('')
    }
  }

  return (
    <section className="ops-page">
      {user?.role === 'Admin' && <AdminSubnav />}

      <div className="ops-heading">
        <div>
          <span className="eyebrow">Canteen counter</span>
          <h1>Pickup counter</h1>
          <p>Verify order numbers, record counter payments, and hand over ready takeaway and pre-orders.</p>
        </div>
        <div className="ops-heading-actions">
          <label className="auto-refresh-toggle">
            <input
              type="checkbox"
              checked={autoRefresh}
              onChange={(event) => setAutoRefresh(event.target.checked)}
            />
            <span>Auto-refresh (10s)</span>
          </label>
          <button className="button button-secondary" type="button" onClick={() => load(false)} disabled={isLoading}>
            <FiRefreshCw aria-hidden="true" /> Refresh
          </button>
        </div>
      </div>

      {summary && (
        <div className="kpi-grid kpi-grid-3">
          <button type="button" className={`kpi-card ${statusFilter === 'Ready' ? 'is-active' : ''}`} onClick={() => setStatusFilter('Ready')}>
            <span>Ready for pickup</span>
            <strong>{summary.readyCount}</strong>
          </button>
          <button type="button" className={`kpi-card ${statusFilter === 'kitchen' ? 'is-active' : ''}`} onClick={() => setStatusFilter('kitchen')}>
            <span>In kitchen</span>
            <strong>{summary.pendingCount + summary.acceptedCount + summary.preparingCount}</strong>
          </button>
          <button type="button" className={`kpi-card ${statusFilter === 'completed' ? 'is-active' : ''}`} onClick={() => setStatusFilter('completed')}>
            <span>Served &amp; collected today</span>
            <strong>{(summary.servedTodayCount ?? 0) + summary.collectedTodayCount}</strong>
          </button>
        </div>
      )}

      <div className="ops-toolbar">
        <div className="status-tabs" role="tablist" aria-label="Counter queue filter">
          {counterTabs.map((tab) => (
            <button
              key={tab.value}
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
              placeholder="Order # or customer"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              aria-label="Search counter orders"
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
        <div className="menu-loading">Loading pickup counter…</div>
      ) : orders.length === 0 ? (
        <div className="menu-empty">
          {statusFilter === 'Ready' ? <FiCheckCircle aria-hidden="true" /> : <FiPackage aria-hidden="true" />}
          <h2>{statusFilter === 'Ready' ? 'All ready orders handed over' : 'No matching orders'}</h2>
          <p>
            {statusFilter === 'Ready'
              ? 'Orders will appear here as soon as kitchen staff mark them ready.'
              : 'Try switching tabs or clearing your search filter.'}
          </p>
        </div>
      ) : (
        <div className="ticket-grid">
          {orders.map((order) => (
            <OrderTicketCard
              key={order.orderId}
              order={order}
              mode="staff"
              busyOrderId={busyOrderId}
              onUpdateStatus={handleUpdateStatus}
              onUpdatePayment={handleUpdatePayment}
            />
          ))}
        </div>
      )}
    </section>
  )
}
