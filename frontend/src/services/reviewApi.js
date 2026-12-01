import httpClient from './httpClient.js'

const reviewApi = {
  summaries: () => httpClient.get('/reviews/summary'),
  byFoodItem: (foodItemId) => httpClient.get(`/reviews/food-items/${foodItemId}`),
  upsert: (payload) => httpClient.post('/reviews', payload),
  remove: (reviewId) => httpClient.delete(`/reviews/${reviewId}`),
}

export default reviewApi
