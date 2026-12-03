import axios from 'axios'
import { getToken } from '../utils/storage'

// In development Vite forwards /api to the backend (see vite.config.js).
// In production the API and the website share one address, so the same relative path works.
const apiClient = axios.create({
  baseURL: '/api',
  timeout: 20000,
  headers: { 'Content-Type': 'application/json' },
})

let unauthorizedHandler = null

/** AuthProvider registers a function here that logs the user out when the server rejects their token. */
export function setUnauthorizedHandler(handler) {
  unauthorizedHandler = handler
}

apiClient.interceptors.request.use((config) => {
  const token = getToken()
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
    config.sentAuth = true
  }
  return config
})

apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
    // A 401 on a request that carried a token means the token expired, the account was
    // deactivated, or the user's role changed. A failed login (no token sent) is not affected.
    if (error.response?.status === 401 && error.config?.sentAuth && unauthorizedHandler) {
      unauthorizedHandler()
    }
    return Promise.reject(error)
  },
)

/** Turns any API error into a sentence a user can read. */
export function getErrorMessage(error, fallback = 'Something went wrong. Please try again.') {
  if (!error?.response) {
    return error?.code === 'ERR_NETWORK' || error?.message === 'Network Error'
      ? 'Cannot reach the server. Check your connection and try again.'
      : fallback
  }

  const data = error.response.data
  if (data?.errors && typeof data.errors === 'object') {
    const first = Object.values(data.errors).flat()[0]
    if (first) return first
  }
  if (typeof data?.detail === 'string' && data.detail) return data.detail
  if (typeof data?.title === 'string' && data.title) return data.title
  if (error.response.status === 403) return 'You do not have permission to do that.'
  return fallback
}

/** Per-field messages from a 400 validation response, keyed by camelCase field name. */
export function getFieldErrors(error) {
  const errors = error?.response?.data?.errors
  if (!errors || typeof errors !== 'object') return {}

  const result = {}
  for (const [key, messages] of Object.entries(errors)) {
    const field = key.replace(/^\$\./, '')
    const name = field.charAt(0).toLowerCase() + field.slice(1)
    const message = Array.isArray(messages) ? messages[0] : messages
    if (message) result[name] = message
  }
  return result
}

export default apiClient
