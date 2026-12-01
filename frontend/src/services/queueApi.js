import httpClient from './httpClient.js'

const queueApi = {
  myPosition: () => httpClient.get('/queue/my-position'),
  byOrder: (orderId) => httpClient.get(`/queue/orders/${orderId}`),
  active: () => httpClient.get('/queue/active'),
}

export default queueApi
