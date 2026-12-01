import httpClient from './httpClient.js'

const analyticsApi = {
  get: (days = 14) => httpClient.get('/admin/analytics', { params: { days } }),
}

export default analyticsApi
