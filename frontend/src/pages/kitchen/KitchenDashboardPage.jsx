import { useCallback, useEffect, useState } from 'react'
import { FiCheckCircle, FiCoffee, FiRefreshCw, FiSearch } from 'react-icons/fi'
import AdminSubnav from '../../components/AdminSubnav.jsx'
import LiveStatusPill from '../../components/LiveStatusPill.jsx'
import OrderTicketCard from '../../components/OrderTicketCard.jsx'
import { useAuth } from '../../context/AuthContext.jsx'
import { useRealtime } from '../../context/RealtimeContext.jsx'
import orderApi from '../../services/orderApi.js'
import getApiError from '../../utils/getApiError.js'

const statusTabs = [
  { value: 'kitchen', label: 'Active kitchen' },
  { value: 'Pending', label: 'Pending' },
  { value: 'Accepted', label: 'Accepted' },
  { value: 'Preparing', label: 'Preparing' },
  { value: 'Ready', label: 'Ready' },
]

export default function KitchenDashboardPage() {
  const { user } = useAuth()
  const { subscribe } = useRealtime()
  const [orders, setOrders] = useState([])
  const [summary, setSummary] = useState(null)
  const [statusFilter, setStatusFilter] = useState('kitchen')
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
          sort: 'oldest',
          limit: 100,
        }),
        orderApi.summary(),
      ])
      setOrders(ordersResult.data)
      setSummary(summaryResult.data)
      setLastSyncedAt(new Date())
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to load kitchen orders.') })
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
    const unsubReconnected = subscribe('Reconnected', () => load(true))
    return () => {
      unsubCreated()
      unsubStatus()
      unsubQueue()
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
      setMessage({ kind: 'success', text: `Order ${order.orderNumber} moved to ${nextStatus}.` })
      await load(true)
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to update order status.') })
    } finally {
      setBusyOrderId('')
    }
  }

  return (
    <section className="ops-page">
      {user?.role === 'Admin' && <AdminSubnav />}

      <div className="ops-heading">
        <div>
          <span className="eyebrow">Kitchen operations</span>
          <h1>Kitchen board</h1>
          <p>Accept incoming takeaway and pre-orders, track preparation, and mark dishes ready for pickup.</p>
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
        <div className="kpi-grid kpi-grid-4">
          <button type="button" className={`kpi-card ${statusFilter === 'Pending' ? 'is-active' : ''}`} onClick={() => setStatusFilter('Pending')}>
            <span>Pending</span>
            <strong>{summary.pendingCount}</strong>
          </button>
          <button type="button" className={`kpi-card ${statusFilter === 'Accepted' ? 'is-active' : ''}`} onClick={() => setStatusFilter('Accepted')}>
            <span>Accepted</span>
            <strong>{summary.acceptedCount}</strong>
          </button>
          <button type="button" className={`kpi-card ${statusFilter === 'Preparing' ? 'is-active' : ''}`} onClick={() => setStatusFilter('Preparing')}>
            <span>Preparing</span>
            <strong>{summary.preparingCount}</strong>
          </button>
          <button type="button" className={`kpi-card ${statusFilter === 'Ready' ? 'is-active' : ''}`} onClick={() => setStatusFilter('Ready')}>
            <span>Ready at counter</span>
            <strong>{summary.readyCount}</strong>
          </button>
        </div>
      )}

      <div className="ops-toolbar">
        <div className="status-tabs" role="tablist" aria-label="Kitchen status filter">
          {statusTabs.map((tab) => (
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
              aria-label="Search orders"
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
          Last synced at {lastSyncedAt.toLocaleTimeString('en-IN', { hour: '2-digit', minute: '2-digit', second: '2-digit' })} · Sorted oldest first (FIFO)
        </p>
      )}

      {message.text && (
        <div className={`page-message page-message-${message.kind}`} role={message.kind === 'error' ? 'alert' : 'status'}>
          {message.text}
        </div>
      )}

      {isLoading && orders.length === 0 ? (
        <div className="menu-loading">Loading kitchen queue…</div>
      ) : orders.length === 0 ? (
        <div className="menu-empty">
          {statusFilter === 'kitchen' ? <FiCheckCircle aria-hidden="true" /> : <FiCoffee aria-hidden="true" />}
          <h2>No orders in this queue</h2>
          <p>New orders placed by students and customers will appear here automatically.</p>
        </div>
      ) : (
        <div className="ticket-grid">
          {orders.map((order) => (
            <OrderTicketCard
              key={order.orderId}
              order={order}
              mode="kitchen"
              busyOrderId={busyOrderId}
              onUpdateStatus={handleUpdateStatus}
            />
          ))}
        </div>
      )}
    </section>
  )
}
