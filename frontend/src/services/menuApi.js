import httpClient from './httpClient.js'

const menuApi = {
  categories: () => httpClient.get('/menu/categories'),
  items: ({ search = '', categoryId = '', sort = 'name' } = {}) => httpClient.get('/menu/items', {
    params: {
      search: search || undefined,
      categoryId: categoryId || undefined,
      sort,
    },
  }),
  item: (foodItemId) => httpClient.get(`/menu/items/${foodItemId}`),
}

export default menuApi
