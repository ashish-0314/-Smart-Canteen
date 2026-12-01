import httpClient from './httpClient.js'

const tableApi = {
  adminList: () => httpClient.get('/admin/tables'),
  adminCreate: (table) => httpClient.post('/admin/tables', table),
  adminUpdate: (tableId, table) => httpClient.put(`/admin/tables/${tableId}`, table),
  adminRotateQr: (tableId) => httpClient.post(`/admin/tables/${tableId}/rotate-qr`),
  adminDelete: (tableId) => httpClient.delete(`/admin/tables/${tableId}`),
  resolveQr: (token) => httpClient.post('/table-sessions/resolve', { token }),
}

export default tableApi
