import { useEffect, useMemo, useRef, useState } from 'react'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'
import { FiClock, FiCreditCard, FiMapPin, FiPackage } from 'react-icons/fi'
import TableSessionBanner from '../components/TableSessionBanner.jsx'
import { useAuth } from '../context/AuthContext.jsx'
import { useCart } from '../context/CartContext.jsx'
import { useTableSession } from '../context/TableSessionContext.jsx'
import orderApi from '../services/orderApi.js'
import getApiError from '../utils/getApiError.js'
import { saveGuestOrderToken } from '../utils/guestOrders.js'

const currency = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })

function toLocalInput(date) {
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60_000)
  return local.toISOString().slice(0, 16)
}

export default function CheckoutPage() {
  const { user, isInitializing } = useAuth()
  const { tableSession } = useTableSession()
  const { items, itemCount, total, clearCart } = useCart()
  const location = useLocation()
  const navigate = useNavigate()
  const minimumPickup = useMemo(() => toLocalInput(new Date(Date.now() + 15 * 60_000)), [])
  const maximumPickup = useMemo(() => toLocalInput(new Date(Date.now() + 7 * 24 * 60 * 60_000)), [])
  const [values, setValues] = useState({
    orderType: tableSession ? 'DineIn' : 'Takeaway',
    pickupTime: minimumPickup,
    guestName: '',
    customerNote: '',
  })
  const [error, setError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const orderPlacementStarted = useRef(false)

  const canPlaceAccountOrder = Boolean(user && (user.role === 'Customer' || user.role === 'Admin'))
  const isGuestDineIn = !user && Boolean(tableSession)

  useEffect(() => {
    if (!tableSession && values.orderType === 'DineIn') {
      setValues((current) => ({ ...current, orderType: 'Takeaway' }))
    }
  }, [tableSession, values.orderType])

  if (isInitializing) return <div className="route-loading" role="status">Restoring your session…</div>
  if (!user && !tableSession) return <Navigate to="/login" replace state={{ from: location }} />
  if (user && !canPlaceAccountOrder) return <Navigate to="/forbidden" replace />
  if (items.length === 0 && !orderPlacementStarted.current) return <Navigate to="/cart" replace />

  const submit = async (event) => {
    event.preventDefault()
    setError('')
    setIsSubmitting(true)
    try {
      const payload = {
        orderType: values.orderType,
        pickupTime: values.orderType === 'PreOrder' ? new Date(values.pickupTime).toISOString() : null,
        tableSessionToken: values.orderType === 'DineIn' ? tableSession?.tableSessionToken ?? null : null,
        guestName: isGuestDineIn && values.guestName.trim() ? values.guestName.trim() : null,
        customerNote: values.customerNote || null,
        items: items.map((item) => ({
          foodItemId: item.foodItemId,
          quantity: item.quantity,
          customization: item.customization || null,
        })),
      }
      const { data } = await orderApi.create(payload)
      if (data.guestAccessToken) {
        saveGuestOrderToken(data.orderId, data.orderNumber, data.guestAccessToken)
      }
      orderPlacementStarted.current = true
      navigate(`/orders/${data.orderId}/track`, { replace: true, state: { order: data, justPlaced: true } })
      clearCart()
    } catch (requestError) {
      setError(getApiError(requestError, 'Unable to place the order.'))
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <section className="order-page checkout-page">
      <TableSessionBanner />
      <div className="section-heading">
        <span className="eyebrow">Checkout</span>
        <h1>{values.orderType === 'DineIn' ? `Order to Table ${tableSession?.tableNumber}.` : 'Choose how to collect.'}</h1>
        <p>The kitchen will receive your order immediately after the server verifies every item, price, and table session.</p>
      </div>
      <form className="checkout-layout" onSubmit={submit}>
        <div className="checkout-form">
          <fieldset className={`order-type-picker ${tableSession && canPlaceAccountOrder ? 'order-type-picker-3' : ''}`}>
            <legend>Order type</legend>
            {tableSession && (
              <label className={values.orderType === 'DineIn' ? 'is-selected' : ''}>
                <input
                  type="radio"
                  name="orderType"
                  value="DineIn"
                  checked={values.orderType === 'DineIn'}
                  onChange={(event) => setValues({ ...values, orderType: event.target.value })}
                />
                <FiMapPin />
                <span>
                  <strong>Dine-in · Table {tableSession.tableNumber}</strong>
                  <small>Served directly to your seat once ready.</small>
                </span>
              </label>
            )}
            {canPlaceAccountOrder && (
              <>
                <label className={values.orderType === 'Takeaway' ? 'is-selected' : ''}>
                  <input
                    type="radio"
                    name="orderType"
                    value="Takeaway"
                    checked={values.orderType === 'Takeaway'}
                    onChange={(event) => setValues({ ...values, orderType: event.target.value })}
                  />
                  <FiPackage />
                  <span>
                    <strong>Takeaway</strong>
                    <small>Order now and collect it when ready.</small>
                  </span>
                </label>
                <label className={values.orderType === 'PreOrder' ? 'is-selected' : ''}>
                  <input
                    type="radio"
                    name="orderType"
                    value="PreOrder"
                    checked={values.orderType === 'PreOrder'}
                    onChange={(event) => setValues({ ...values, orderType: event.target.value })}
                  />
                  <FiClock />
                  <span>
                    <strong>Pre-order</strong>
                    <small>Choose a pickup time within the next seven days.</small>
                  </span>
                </label>
              </>
            )}
          </fieldset>

          {isGuestDineIn && (
            <label className="checkout-field">
              Your name <span className="optional">optional — helps staff serve the right guest at the table</span>
              <input
                maxLength="120"
                placeholder="e.g. Aarav"
                value={values.guestName}
                onChange={(event) => setValues({ ...values, guestName: event.target.value })}
              />
            </label>
          )}

          {isGuestDineIn && (
            <p className="muted" style={{ margin: 0 }}>
              Ordering as a guest at Table {tableSession.tableNumber}. Want takeaway or saved order history?{' '}
              <Link className="text-link" to="/login" state={{ from: location }}>Log in</Link>
            </p>
          )}

          {!tableSession && canPlaceAccountOrder && (
            <p className="muted" style={{ margin: 0 }}>
              Sitting at a canteen table? Scan the QR code on your table to enable dine-in table service.
            </p>
          )}

          {values.orderType === 'PreOrder' && (
            <label className="checkout-field">
              Pickup time
              <input
                type="datetime-local"
                required
                min={minimumPickup}
                max={maximumPickup}
                value={values.pickupTime}
                onChange={(event) => setValues({ ...values, pickupTime: event.target.value })}
              />
            </label>
          )}

          <label className="checkout-field">
            Order note <span className="optional">optional</span>
            <textarea
              rows="3"
              maxLength="500"
              value={values.customerNote}
              placeholder="One note for the whole order"
              onChange={(event) => setValues({ ...values, customerNote: event.target.value })}
            />
          </label>

          <div className="payment-option">
            <FiCreditCard />
            <div>
              <strong>Pay at the counter</strong>
              <span>Online payment will be added in a later phase.</span>
            </div>
          </div>

          {error && <div className="page-message page-message-error" role="alert">{error}</div>}
        </div>
        <aside className="order-summary">
          <span className="eyebrow">Order total</span>
          <dl>
            <div><dt>Items</dt><dd>{itemCount}</dd></div>
            {values.orderType === 'DineIn' && tableSession && (
              <div><dt>Table</dt><dd>Table {tableSession.tableNumber}</dd></div>
            )}
            <div><dt>Payment</dt><dd>At counter</dd></div>
            <div className="summary-total"><dt>Total</dt><dd>{currency.format(total)}</dd></div>
          </dl>
          <button className="button button-primary" type="submit" disabled={isSubmitting}>
            {isSubmitting ? 'Placing order…' : values.orderType === 'DineIn' ? `Send to kitchen (Table ${tableSession?.tableNumber})` : 'Place order'}
          </button>
        </aside>
      </form>
    </section>
  )
}
