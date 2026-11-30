import httpClient from './httpClient.js'

const orderApi = {
  create: (order) => httpClient.post('/orders', order),
  mine: () => httpClient.get('/orders/my'),
  get: (orderId) => httpClient.get(`/orders/${orderId}`),
  cancel: (orderId) => httpClient.post(`/orders/${orderId}/cancel`),
}

export default orderApi
