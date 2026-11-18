import axios from 'axios'

const httpClient = axios.create({
  baseURL: import.meta.env.VITE_API_URL || '/api',
  timeout: 10_000,
  headers: { Accept: 'application/json' },
})

httpClient.interceptors.request.use((config) => {
  try {
    const session = JSON.parse(sessionStorage.getItem('smart-canteen-auth'))
    if (session?.accessToken) config.headers.Authorization = `Bearer ${session.accessToken}`
  } catch {
    sessionStorage.removeItem('smart-canteen-auth')
  }
  return config
})

export default httpClient
