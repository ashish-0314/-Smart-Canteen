import httpClient from './httpClient.js'

const adminMenuApi = {
  categories: () => httpClient.get('/admin/menu/categories'),
  createCategory: (values) => httpClient.post('/admin/menu/categories', values),
  updateCategory: (categoryId, values) => httpClient.put(`/admin/menu/categories/${categoryId}`, values),
  deleteCategory: (categoryId) => httpClient.delete(`/admin/menu/categories/${categoryId}`),
  items: () => httpClient.get('/admin/menu/items'),
  createItem: (values) => httpClient.post('/admin/menu/items', values),
  updateItem: (foodItemId, values) => httpClient.put(`/admin/menu/items/${foodItemId}`, values),
  setAvailability: (foodItemId, isAvailable) => httpClient.patch(`/admin/menu/items/${foodItemId}/availability`, { isAvailable }),
  deleteItem: (foodItemId) => httpClient.delete(`/admin/menu/items/${foodItemId}`),
}

export default adminMenuApi
