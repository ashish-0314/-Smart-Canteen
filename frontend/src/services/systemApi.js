import httpClient from './httpClient.js'

const systemApi = {
  getStatus: () => httpClient.get('/system'),
}

export default systemApi
