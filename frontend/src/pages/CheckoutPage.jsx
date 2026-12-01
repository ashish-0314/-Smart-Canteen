import { useMemo, useRef, useState } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import { FiClock, FiCreditCard, FiPackage } from 'react-icons/fi'
import { useCart } from '../context/CartContext.jsx'
import orderApi from '../services/orderApi.js'
import getApiError from '../utils/getApiError.js'

const currency = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })

function toLocalInput(date) {
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60_000)
  return local.toISOString().slice(0, 16)
}

export default function CheckoutPage() {
  const { items, itemCount, total, clearCart } = useCart()
  const navigate = useNavigate()
  const minimumPickup = useMemo(() => toLocalInput(new Date(Date.now() + 15 * 60_000)), [])
  const maximumPickup = useMemo(() => toLocalInput(new Date(Date.now() + 7 * 24 * 60 * 60_000)), [])
  const [values, setValues] = useState({ orderType: 'Takeaway', pickupTime: minimumPickup, customerNote: '' })
  const [error, setError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const orderPlacementStarted = useRef(false)

  if (items.length === 0 && !orderPlacementStarted.current) return <Navigate to="/cart" replace />

  const submit = async (event) => {
    event.preventDefault()
    setError('')
    setIsSubmitting(true)
    try {
      const payload = {
        orderType: values.orderType,
        pickupTime: values.orderType === 'PreOrder' ? new Date(values.pickupTime).toISOString() : null,
        customerNote: values.customerNote || null,
        items: items.map((item) => ({ foodItemId: item.foodItemId, quantity: item.quantity, customization: item.customization || null })),
      }
      const { data } = await orderApi.create(payload)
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
      <div className="section-heading"><span className="eyebrow">Checkout</span><h1>Choose how to collect.</h1><p>The kitchen will receive your order after the API verifies every item and price.</p></div>
      <form className="checkout-layout" onSubmit={submit}>
        <div className="checkout-form">
          <fieldset className="order-type-picker">
            <legend>Order type</legend>
            <label className={values.orderType === 'Takeaway' ? 'is-selected' : ''}><input type="radio" name="orderType" value="Takeaway" checked={values.orderType === 'Takeaway'} onChange={(event) => setValues({ ...values, orderType: event.target.value })} /><FiPackage /><span><strong>Takeaway</strong><small>Order now and collect it when ready.</small></span></label>
            <label className={values.orderType === 'PreOrder' ? 'is-selected' : ''}><input type="radio" name="orderType" value="PreOrder" checked={values.orderType === 'PreOrder'} onChange={(event) => setValues({ ...values, orderType: event.target.value })} /><FiClock /><span><strong>Pre-order</strong><small>Choose a pickup time within the next seven days.</small></span></label>
          </fieldset>
          {values.orderType === 'PreOrder' && <label className="checkout-field">Pickup time<input type="datetime-local" required min={minimumPickup} max={maximumPickup} value={values.pickupTime} onChange={(event) => setValues({ ...values, pickupTime: event.target.value })} /></label>}
          <label className="checkout-field">Order note <span className="optional">optional</span><textarea rows="3" maxLength="500" value={values.customerNote} placeholder="One note for the whole order" onChange={(event) => setValues({ ...values, customerNote: event.target.value })} /></label>
          <div className="payment-option"><FiCreditCard /><div><strong>Pay at the counter</strong><span>Online payment will be added in a later phase.</span></div></div>
          {error && <div className="page-message page-message-error" role="alert">{error}</div>}
        </div>
        <aside className="order-summary">
          <span className="eyebrow">Order total</span>
          <dl><div><dt>Items</dt><dd>{itemCount}</dd></div><div><dt>Payment</dt><dd>At counter</dd></div><div className="summary-total"><dt>Total</dt><dd>{currency.format(total)}</dd></div></dl>
          <button className="button button-primary" type="submit" disabled={isSubmitting}>{isSubmitting ? 'Placing order…' : 'Place order'}</button>
        </aside>
      </form>
    </section>
  )
}
