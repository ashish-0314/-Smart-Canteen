import httpClient from './httpClient.js'

const adminUserApi = {
  list: (params) => httpClient.get('/admin/users', { params }),
  create: (user) => httpClient.post('/admin/users', user),
  updateRole: (userId, role) => httpClient.patch(`/admin/users/${userId}/role`, { role }),
  updateStatus: (userId, isActive) => httpClient.patch(`/admin/users/${userId}/status`, { isActive }),
}

export default adminUserApi
