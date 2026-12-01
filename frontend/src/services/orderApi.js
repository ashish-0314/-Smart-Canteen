import httpClient from './httpClient.js'
import { getGuestOrderToken } from '../utils/guestOrders.js'

function guestHeaders(orderId) {
  const token = getGuestOrderToken(orderId)
  return token ? { headers: { 'X-Guest-Order-Token': token } } : undefined
}

const orderApi = {
  create: (order) => httpClient.post('/orders', order),
  mine: () => httpClient.get('/orders/my'),
  get: (orderId) => httpClient.get(`/orders/${orderId}`, guestHeaders(orderId)),
  cancel: (orderId) => httpClient.post(`/orders/${orderId}/cancel`, null, guestHeaders(orderId)),
  listOperational: (params) => httpClient.get('/orders', { params }),
  summary: () => httpClient.get('/orders/summary'),
  updateStatus: (orderId, status) => httpClient.put(`/orders/${orderId}/status`, { status }),
  updatePaymentStatus: (orderId, paymentStatus) =>
    httpClient.patch(`/orders/${orderId}/payment-status`, { paymentStatus }),
}

export default orderApi
