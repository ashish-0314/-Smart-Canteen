import { useCallback, useEffect, useState } from 'react'
import { FiCheckCircle, FiCreditCard, FiShield, FiXCircle } from 'react-icons/fi'
import paymentApi from '../services/paymentApi.js'
import getApiError from '../utils/getApiError.js'

const currency = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })

export default function MockPaymentPanel({ order, onPaymentUpdated }) {
  const [intent, setIntent] = useState(null)
  const [attempts, setAttempts] = useState([])
  const [busy, setBusy] = useState('')
  const [message, setMessage] = useState({ kind: '', text: '' })

  const loadAttempts = useCallback(() => {
    paymentApi.byOrder(order.orderId)
      .then(({ data }) => setAttempts(data))
      .catch(() => {})
  }, [order.orderId])

  useEffect(() => {
    loadAttempts()
  }, [loadAttempts, order.paymentStatus])

  const startOnlinePayment = async () => {
    setBusy('create')
    setMessage({ kind: '', text: '' })
    try {
      const { data } = await paymentApi.create(order.orderId)
      setIntent(data)
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Unable to initialize online payment.') })
    } finally {
      setBusy('')
    }
  }

  const completePayment = async (outcome) => {
    if (!intent) return
    setBusy(outcome)
    setMessage({ kind: '', text: '' })
    try {
      const signature = outcome === 'Paid' ? intent.mockApproveSignature : intent.mockFailSignature
      const { data } = await paymentApi.verify(order.orderId, {
        paymentId: intent.payment.paymentId,
        providerOrderId: intent.payment.providerOrderId,
        outcome,
        signature,
      })
      setIntent(null)
      setMessage({
        kind: outcome === 'Paid' ? 'success' : 'error',
        text: outcome === 'Paid'
          ? `Payment verified! Ref: ${data.transactionReference}`
          : 'Simulated payment failure recorded. You may retry or pay at the counter.',
      })
      loadAttempts()
      onPaymentUpdated?.()
    } catch (requestError) {
      setMessage({ kind: 'error', text: getApiError(requestError, 'Payment verification failed.') })
    } finally {
      setBusy('')
    }
  }

  const canPayOnline =
    order.orderStatus !== 'Cancelled'
    && (order.paymentStatus === 'Pending' || order.paymentStatus === 'Failed')

  const paidAttempt = attempts.find((item) => item.paymentStatus === 'Paid')

  return (
    <div className="payment-panel">
      <div className="payment-panel-head">
        <span className="eyebrow">Payment</span>
        <strong className={`payment-tag payment-${order.paymentStatus.toLowerCase()}`}>
          {order.paymentStatus}
        </strong>
      </div>

      {paidAttempt && (
        <p className="payment-receipt">
          <FiCheckCircle aria-hidden="true" /> Paid {currency.format(paidAttempt.amount)} via {paidAttempt.provider} · Ref <code>{paidAttempt.transactionReference}</code>
        </p>
      )}

      {message.text && (
        <div className={`page-message page-message-${message.kind}`} role={message.kind === 'error' ? 'alert' : 'status'}>
          {message.text}
        </div>
      )}

      {canPayOnline && !intent && (
        <div className="payment-start">
          <p className="muted" style={{ margin: 0 }}>
            Pay at the counter when collecting, or test the signed mock online payment flow now.
          </p>
          <button
            className="button button-primary button-compact"
            type="button"
            disabled={busy === 'create'}
            onClick={startOnlinePayment}
          >
            <FiCreditCard aria-hidden="true" /> {busy === 'create' ? 'Starting gateway…' : `Pay ${currency.format(order.totalAmount)} online (Mock)`}
          </button>
        </div>
      )}

      {canPayOnline && intent && (
        <div className="mock-gateway-box">
          <div className="mock-gateway-title">
            <FiShield aria-hidden="true" />
            <div>
              <strong>Mock Online Gateway</strong>
              <span>Order {intent.payment.providerOrderId} · {currency.format(intent.payment.amount)}</span>
            </div>
          </div>
          <p className="muted" style={{ margin: 0 }}>
            The server verifies an HMAC-SHA256 gateway signature before marking any online payment as paid.
          </p>
          <div className="mock-gateway-actions">
            <button
              className="button button-primary button-compact"
              type="button"
              disabled={Boolean(busy)}
              onClick={() => completePayment('Paid')}
            >
              <FiCheckCircle aria-hidden="true" /> {busy === 'Paid' ? 'Verifying…' : 'Approve payment'}
            </button>
            <button
              className="button button-danger-subtle button-compact"
              type="button"
              disabled={Boolean(busy)}
              onClick={() => completePayment('Failed')}
            >
              <FiXCircle aria-hidden="true" /> {busy === 'Failed' ? 'Recording…' : 'Simulate failure'}
            </button>
          </div>
        </div>
      )}
    </div>
  )
}
