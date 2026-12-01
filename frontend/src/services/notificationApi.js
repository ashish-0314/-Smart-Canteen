import httpClient from './httpClient.js'

const notificationApi = {
  list: () => httpClient.get('/notifications'),
  markRead: (notificationId) => httpClient.put(`/notifications/${notificationId}/read`),
  markAllRead: () => httpClient.put('/notifications/read-all'),
}

export default notificationApi
