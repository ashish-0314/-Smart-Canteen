import { FiMapPin, FiX } from 'react-icons/fi'
import { Link } from 'react-router-dom'
import { useTableSession } from '../context/TableSessionContext.jsx'
import { listGuestOrders } from '../utils/guestOrders.js'

const timeOnly = new Intl.DateTimeFormat('en-IN', { timeStyle: 'short' })

export default function TableSessionBanner() {
  const { tableSession, clearTableSession } = useTableSession()
  if (!tableSession) return null

  const recentGuestOrder = listGuestOrders()[0]

  return (
    <div className="table-banner" role="status">
      <div className="table-banner-info">
        <span className="table-banner-icon"><FiMapPin aria-hidden="true" /></span>
        <div>
          <strong>Ordering for Table {tableSession.tableNumber}</strong>
          <span>
            Dine-in QR verified · Seats {tableSession.capacity} · Session active until {timeOnly.format(new Date(tableSession.expiresAt))}
          </span>
        </div>
      </div>
      <div className="table-banner-actions">
        {recentGuestOrder && (
          <Link className="text-link" to={`/orders/${recentGuestOrder.orderId}/track`}>
            Track {recentGuestOrder.orderNumber}
          </Link>
        )}
        <button className="table-leave-btn" type="button" onClick={clearTableSession}>
          <FiX aria-hidden="true" /> Leave table
        </button>
      </div>
    </div>
  )
}
