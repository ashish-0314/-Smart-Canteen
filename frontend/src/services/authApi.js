import httpClient from './httpClient.js'

const authApi = {
  register: (details) => httpClient.post('/auth/register', details),
  login: (credentials) => httpClient.post('/auth/login', credentials),
  profile: () => httpClient.get('/auth/profile'),
}

export default authApi
