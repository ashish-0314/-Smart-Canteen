import { FiCalendar, FiCheckCircle, FiClock, FiCreditCard, FiPhone, FiUser } from 'react-icons/fi'

const currency = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })
const dateTime = new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeStyle: 'short' })

function formatElapsed(createdAt) {
  const minutes = Math.max(0, Math.floor((Date.now() - new Date(createdAt).getTime()) / 60000))
  if (minutes < 1) return 'Just now'
  if (minutes < 60) return `${minutes}m ago`
  const hours = Math.floor(minutes / 60)
  return `${hours}h ${minutes % 60}m ago`
}

export default function OrderTicketCard({
  order,
  mode,
  busyOrderId,
  onUpdateStatus,
  onUpdatePayment,
  onCancel,
}) {
  const isBusy = busyOrderId === order.orderId
  const itemCount = order.items.reduce((sum, item) => sum + item.quantity, 0)

  const renderStatusAction = () => {
    if (mode === 'kitchen') {
      if (order.orderStatus === 'Pending') {
        return (
          <button
            className="button button-primary button-compact"
            type="button"
            disabled={isBusy}
            onClick={() => onUpdateStatus(order, 'Accepted')}
          >
            {isBusy ? 'Updating…' : 'Accept order'}
          </button>
        )
      }
      if (order.orderStatus === 'Accepted') {
        return (
          <button
            className="button button-primary button-compact"
            type="button"
            disabled={isBusy}
            onClick={() => onUpdateStatus(order, 'Preparing')}
          >
            {isBusy ? 'Updating…' : 'Start preparing'}
          </button>
        )
      }
      if (order.orderStatus === 'Preparing') {
        return (
          <button
            className="button button-primary button-compact"
            type="button"
            disabled={isBusy}
            onClick={() => onUpdateStatus(order, 'Ready')}
          >
            {isBusy ? 'Updating…' : 'Mark ready'}
          </button>
        )
      }
      if (order.orderStatus === 'Ready') {
        return (
          <span className="ticket-hint">
            <FiCheckCircle aria-hidden="true" /> {order.orderType === 'DineIn' ? `Ready for Table ${order.tableNumber}` : 'Waiting at pickup counter'}
          </span>
        )
      }
      return null
    }

    if (mode === 'staff') {
      if (order.orderStatus === 'Ready') {
        const nextStatus = order.orderType === 'DineIn' ? 'Served' : 'Collected'
        return (
          <button
            className="button button-primary button-compact"
            type="button"
            disabled={isBusy}
            onClick={() => onUpdateStatus(order, nextStatus)}
          >
            {isBusy ? 'Updating…' : nextStatus === 'Served' ? `Serve Table ${order.tableNumber}` : 'Mark collected'}
          </button>
        )
      }
      if (order.orderStatus === 'Served') {
        return <span className="ticket-hint"><FiCheckCircle aria-hidden="true" /> Served at Table {order.tableNumber}</span>
      }
      if (order.orderStatus === 'Collected') {
        return <span className="ticket-hint"><FiCheckCircle aria-hidden="true" /> Handed over</span>
      }
      return <span className="ticket-hint">In kitchen ({order.orderStatus})</span>
    }

    // Admin mode supports full valid state progression + pending cancellation.
    if (order.orderStatus === 'Pending') {
      return (
        <>
          <button
            className="button button-primary button-compact"
            type="button"
            disabled={isBusy}
            onClick={() => onUpdateStatus(order, 'Accepted')}
          >
            {isBusy ? 'Updating…' : 'Accept'}
          </button>
          {onCancel && (
            <button
              className="button button-danger-subtle button-compact"
              type="button"
              disabled={isBusy}
              onClick={() => onCancel(order)}
            >
              Cancel
            </button>
          )}
        </>
      )
    }
    if (order.orderStatus === 'Accepted') {
      return (
        <button
          className="button button-primary button-compact"
          type="button"
          disabled={isBusy}
          onClick={() => onUpdateStatus(order, 'Preparing')}
        >
          {isBusy ? 'Updating…' : 'Start preparing'}
        </button>
      )
    }
    if (order.orderStatus === 'Preparing') {
      return (
        <button
          className="button button-primary button-compact"
          type="button"
          disabled={isBusy}
          onClick={() => onUpdateStatus(order, 'Ready')}
        >
          {isBusy ? 'Updating…' : 'Mark ready'}
        </button>
      )
    }
    if (order.orderStatus === 'Ready') {
      const nextStatus = order.orderType === 'DineIn' ? 'Served' : 'Collected'
      return (
        <button
          className="button button-primary button-compact"
          type="button"
          disabled={isBusy}
          onClick={() => onUpdateStatus(order, nextStatus)}
        >
          {isBusy ? 'Updating…' : nextStatus === 'Served' ? 'Mark served' : 'Mark collected'}
        </button>
      )
    }
    return null
  }

  const canMarkPaid =
    (mode === 'staff' || mode === 'admin')
    && order.paymentStatus === 'Pending'
    && order.orderStatus !== 'Cancelled'

  const canRefund = mode === 'admin' && order.paymentStatus === 'Paid'

  return (
    <article className={`ticket-card ticket-status-${order.orderStatus.toLowerCase()}`}>
      <header className="ticket-header">
        <div>
          <div className="ticket-badges">
            <span className={`order-type-pill type-${order.orderType.toLowerCase()}`}>
              {order.orderType === 'PreOrder' ? 'Pre-order' : order.orderType === 'DineIn' ? 'Dine-in' : 'Takeaway'}
            </span>
            {order.tableNumber && (
              <span className="table-pill">Table {order.tableNumber}</span>
            )}
            {order.queueToken && (
              <span className="queue-pill">{order.queueToken}</span>
            )}
            <span className={`status-pill status-${order.orderStatus.toLowerCase()}`}>
              {order.orderStatus}
            </span>
          </div>
          <h2>{order.orderNumber}</h2>
        </div>
        <div className="ticket-meta-right">
          <strong>{currency.format(order.totalAmount)}</strong>
          <span>{formatElapsed(order.createdAt)}</span>
        </div>
      </header>

      <div className="ticket-customer">
        <span><FiUser aria-hidden="true" /> {order.customerName}{order.isGuestOrder ? ' (Guest)' : ''}</span>
        {order.customerPhone && <span><FiPhone aria-hidden="true" /> {order.customerPhone}</span>}
        <span><FiClock aria-hidden="true" /> Est. {dateTime.format(new Date(order.estimatedReadyAt))}</span>
        {order.pickupTime && (
          <span className="pickup-highlight">
            <FiCalendar aria-hidden="true" /> Pickup {dateTime.format(new Date(order.pickupTime))}
          </span>
        )}
      </div>

      <ul className="ticket-items" aria-label={`Items in ${order.orderNumber}`}>
        {order.items.map((item) => (
          <li key={item.orderItemId}>
            <div className="ticket-item-line">
              <span className="ticket-qty">{item.quantity}×</span>
              <div>
                <strong>{item.foodItemName}</strong>
                {item.customization && <small>{item.customization}</small>}
              </div>
            </div>
            <span className="ticket-item-price">{currency.format(item.subtotal)}</span>
          </li>
        ))}
      </ul>

      {order.customerNote && (
        <p className="ticket-note">
          <strong>Note:</strong> {order.customerNote}
        </p>
      )}

      <footer className="ticket-footer">
        <div className="ticket-payment">
          <FiCreditCard aria-hidden="true" />
          <span>{itemCount} {itemCount === 1 ? 'item' : 'items'} · Pay at counter · </span>
          <strong className={`payment-tag payment-${order.paymentStatus.toLowerCase()}`}>
            {order.paymentStatus}
          </strong>
        </div>

        <div className="ticket-actions">
          {canMarkPaid && onUpdatePayment && (
            <button
              className="button button-secondary button-compact"
              type="button"
              disabled={isBusy}
              onClick={() => onUpdatePayment(order, 'Paid')}
            >
              Mark paid
            </button>
          )}
          {canRefund && onUpdatePayment && (
            <button
              className="text-button danger-link"
              type="button"
              disabled={isBusy}
              onClick={() => onUpdatePayment(order, 'Refunded')}
            >
              Refund
            </button>
          )}
          {renderStatusAction()}
        </div>
      </footer>
    </article>
  )
}
