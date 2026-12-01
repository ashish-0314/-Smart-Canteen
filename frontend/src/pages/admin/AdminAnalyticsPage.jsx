import { useCallback, useEffect, useState } from 'react'
import { FiRefreshCw } from 'react-icons/fi'
import { Link } from 'react-router-dom'
import AdminSubnav from '../../components/AdminSubnav.jsx'
import analyticsApi from '../../services/analyticsApi.js'
import getApiError from '../../utils/getApiError.js'

const currency = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 0 })
const currencyExact = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })
const shortDate = new Intl.DateTimeFormat('en-IN', { day: 'numeric', month: 'short' })
const dateTime = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeStyle: 'short' })

export default function AdminAnalyticsPage() {
  const [days, setDays] = useState(14)
  const [data, setData] = useState(null)
  const [hoveredDay, setHoveredDay] = useState(null)
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')

  const load = useCallback(() => {
    setIsLoading(true)
    setError('')
    analyticsApi.get(days)
      .then((res) => setData(res.data))
      .catch((requestError) => setError(getApiError(requestError, 'Unable to load analytics.')))
      .finally(() => setIsLoading(false))
  }, [days])

  useEffect(() => {
    load()
  }, [load])

  const maxDailyRevenue = data ? Math.max(100, ...data.dailySales.map((d) => Number(d.revenue) || 0)) : 100
  const maxItemQty = data && data.popularItems.length > 0 ? Math.max(1, ...data.popularItems.map((i) => i.totalQuantity)) : 1
  const totalTypedOrders = data ? Math.max(1, data.orderTypeBreakdown.reduce((sum, entry) => sum + entry.count, 0)) : 1

  return (
    <section className="ops-page">
      <AdminSubnav />

      <div className="ops-heading">
        <div>
          <span className="eyebrow">Business intelligence</span>
          <h1>Sales &amp; analytics</h1>
          <p>Revenue trends, order channel mix, and top-performing menu items calculated directly from SQL Server.</p>
        </div>
        <div className="ops-heading-actions">
          <select
            className="analytics-range-select"
            value={days}
            onChange={(event) => setDays(Number(event.target.value))}
            aria-label="Analytics time range"
          >
            <option value={7}>Last 7 days</option>
            <option value={14}>Last 14 days</option>
            <option value={30}>Last 30 days</option>
          </select>
          <button className="button button-secondary" type="button" onClick={load} disabled={isLoading}>
            <FiRefreshCw aria-hidden="true" /> Refresh
          </button>
        </div>
      </div>

      {error && <div className="page-message page-message-error" role="alert">{error}</div>}

      {isLoading && !data ? (
        <div className="menu-loading">Loading analytics…</div>
      ) : data && (
        <>
          <div className="kpi-grid kpi-grid-5">
            <div className="kpi-card kpi-card-static">
              <span>Total revenue</span>
              <strong>{currency.format(data.totalRevenue)}</strong>
              <small>Paid: {currency.format(data.paidRevenue)}</small>
            </div>
            <div className="kpi-card kpi-card-static">
              <span>Total orders</span>
              <strong>{data.totalOrders}</strong>
              <small>{data.activeOrders} active · {data.completedOrders} completed</small>
            </div>
            <div className="kpi-card kpi-card-static">
              <span>Average order</span>
              <strong>{currencyExact.format(data.averageOrderValue)}</strong>
              <small>{data.cancelledOrders} cancelled overall</small>
            </div>
            <div className="kpi-card kpi-card-static">
              <span>Customers</span>
              <strong>{data.totalCustomers}</strong>
              <small>Registered accounts</small>
            </div>
            <div className="kpi-card kpi-card-static">
              <span>Team members</span>
              <strong>{data.totalStaff}</strong>
              <small>Admin, kitchen &amp; counter</small>
            </div>
          </div>

          <div className="analytics-grid">
            <article className="analytics-card analytics-card-wide">
              <div className="panel-heading">
                <div>
                  <span className="eyebrow">Revenue trend ({data.days} days)</span>
                  <h2>Daily sales</h2>
                </div>
                <div className="chart-legend">
                  <span><i className="legend-dot legend-total" /> Order value</span>
                  <span><i className="legend-dot legend-paid" /> Paid</span>
                </div>
              </div>

              {hoveredDay && (
                <div className="chart-tooltip">
                  <strong>{shortDate.format(new Date(`${hoveredDay.date}T00:00:00Z`))}</strong>
                  <span>{hoveredDay.orderCount} {hoveredDay.orderCount === 1 ? 'order' : 'orders'} · Total {currencyExact.format(hoveredDay.revenue)} · Paid {currencyExact.format(hoveredDay.paidRevenue)}</span>
                </div>
              )}

              <div className="svg-chart-wrap">
                <svg viewBox="0 0 680 220" className="revenue-chart" role="img" aria-label="Daily revenue bar chart">
                  {[0, 0.5, 1].map((ratio) => {
                    const y = 185 - ratio * 155
                    return (
                      <g key={ratio}>
                        <line x1="48" x2="668" y1={y} y2={y} stroke="#e3e7e1" strokeDasharray={ratio === 0 ? undefined : '4 4'} />
                        <text x="42" y={y + 4} textAnchor="end" fontSize="10" fill="#68736f">
                          {currency.format(maxDailyRevenue * ratio)}
                        </text>
                      </g>
                    )
                  })}

                  {data.dailySales.map((point, index) => {
                    const slotWidth = 620 / data.dailySales.length
                    const barWidth = Math.max(8, Math.min(28, slotWidth * 0.62))
                    const x = 48 + index * slotWidth + (slotWidth - barWidth) / 2
                    const totalH = (Number(point.revenue) / maxDailyRevenue) * 155
                    const paidH = (Number(point.paidRevenue) / maxDailyRevenue) * 155
                    const showLabel = data.dailySales.length <= 14 || index % Math.ceil(data.dailySales.length / 10) === 0
                    return (
                      <g
                        key={point.date}
                        className="chart-bar-group"
                        onMouseEnter={() => setHoveredDay(point)}
                        onMouseLeave={() => setHoveredDay(null)}
                      >
                        <rect x={x} y={185 - totalH} width={barWidth} height={Math.max(2, totalH)} rx="4" fill="#1c604d" opacity="0.88" />
                        {paidH > 0 && (
                          <rect x={x + barWidth * 0.22} y={185 - paidH} width={barWidth * 0.56} height={paidH} rx="3" fill="#dceb86" />
                        )}
                        {showLabel && (
                          <text x={x + barWidth / 2} y="206" textAnchor="middle" fontSize="9.5" fill="#68736f">
                            {shortDate.format(new Date(`${point.date}T00:00:00Z`))}
                          </text>
                        )}
                      </g>
                    )
                  })}
                </svg>
              </div>
            </article>

            <article className="analytics-card">
              <div className="panel-heading">
                <div>
                  <span className="eyebrow">Ordering channels</span>
                  <h2>Order types</h2>
                </div>
              </div>
              <div className="bar-breakdown-list">
                {data.orderTypeBreakdown.map((entry) => {
                  const pct = Math.round((entry.count / totalTypedOrders) * 100)
                  const label = entry.orderType === 'PreOrder' ? 'Pre-order' : entry.orderType === 'DineIn' ? 'Dine-in (QR)' : 'Takeaway'
                  return (
                    <div className="bar-breakdown-row" key={entry.orderType}>
                      <div className="bar-breakdown-head">
                        <strong>{label}</strong>
                        <span>{entry.count} ({pct}%) · {currency.format(entry.revenue)}</span>
                      </div>
                      <div className="bar-track">
                        <span className={`bar-fill bar-fill-${entry.orderType.toLowerCase()}`} style={{ width: `${pct}%` }} />
                      </div>
                    </div>
                  )
                })}
              </div>
            </article>

            <article className="analytics-card">
              <div className="panel-heading">
                <div>
                  <span className="eyebrow">Top sellers</span>
                  <h2>Popular food items</h2>
                </div>
              </div>
              {data.popularItems.length === 0 ? (
                <p className="muted">No completed item sales yet.</p>
              ) : (
                <div className="bar-breakdown-list">
                  {data.popularItems.map((item) => {
                    const pct = Math.max(6, Math.round((item.totalQuantity / maxItemQty) * 100))
                    return (
                      <div className="bar-breakdown-row" key={item.foodItemId}>
                        <div className="bar-breakdown-head">
                          <strong>{item.foodItemName}</strong>
                          <span>{item.totalQuantity} sold · {currency.format(item.totalRevenue)}</span>
                        </div>
                        <div className="bar-track">
                          <span className="bar-fill bar-fill-popular" style={{ width: `${pct}%` }} />
                        </div>
                      </div>
                    )
                  })}
                </div>
              )}
            </article>

            <article className="analytics-card analytics-card-wide">
              <div className="panel-heading">
                <div>
                  <span className="eyebrow">Latest activity</span>
                  <h2>Recent orders</h2>
                </div>
                <Link className="text-link" to="/admin/orders">Open operations →</Link>
              </div>
              {data.recentOrders.length === 0 ? (
                <p className="muted">No orders recorded yet.</p>
              ) : (
                <div className="table-scroll">
                  <table className="analytics-table">
                    <thead>
                      <tr>
                        <th>Order</th>
                        <th>Customer</th>
                        <th>Type</th>
                        <th>Status</th>
                        <th>Payment</th>
                        <th style={{ textAlign: 'right' }}>Amount</th>
                      </tr>
                    </thead>
                    <tbody>
                      {data.recentOrders.map((order) => (
                        <tr key={order.orderId}>
                          <td>
                            <Link className="text-link" to={`/orders/${order.orderId}/track`}>{order.orderNumber}</Link>
                            <small className="table-sub">{dateTime.format(new Date(order.createdAt))}</small>
                          </td>
                          <td>{order.customerName}</td>
                          <td>
                            {order.orderType === 'DineIn' ? `Dine-in (T-${order.tableNumber})` : order.orderType === 'PreOrder' ? 'Pre-order' : 'Takeaway'}
                          </td>
                          <td><span className={`status-pill status-${order.orderStatus.toLowerCase()}`}>{order.orderStatus}</span></td>
                          <td><strong className={`payment-tag payment-${order.paymentStatus.toLowerCase()}`}>{order.paymentStatus}</strong></td>
                          <td style={{ textAlign: 'right', fontWeight: 700 }}>{currencyExact.format(order.totalAmount)}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </article>
          </div>
        </>
      )}
    </section>
  )
}
