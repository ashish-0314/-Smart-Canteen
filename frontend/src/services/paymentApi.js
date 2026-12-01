import httpClient from './httpClient.js'
import { getGuestOrderToken } from '../utils/guestOrders.js'

function guestHeaders(orderId) {
  const token = getGuestOrderToken(orderId)
  return token ? { headers: { 'X-Guest-Order-Token': token } } : undefined
}

const paymentApi = {
  create: (orderId) => httpClient.post('/payments/create', { orderId }, guestHeaders(orderId)),
  verify: (orderId, payload) => httpClient.post('/payments/verify', payload, guestHeaders(orderId)),
  byOrder: (orderId) => httpClient.get(`/payments/order/${orderId}`, guestHeaders(orderId)),
}

export default paymentApi
