import httpClient from './httpClient.js'

const orderApi = {
  create: (order) => httpClient.post('/orders', order),
  mine: () => httpClient.get('/orders/my'),
  get: (orderId) => httpClient.get(`/orders/${orderId}`),
  cancel: (orderId) => httpClient.post(`/orders/${orderId}/cancel`),
  listOperational: (params) => httpClient.get('/orders', { params }),
  summary: () => httpClient.get('/orders/summary'),
  updateStatus: (orderId, status) => httpClient.put(`/orders/${orderId}/status`, { status }),
  updatePaymentStatus: (orderId, paymentStatus) =>
    httpClient.patch(`/orders/${orderId}/payment-status`, { paymentStatus }),
}

export default orderApi
