import apiClient from './apiClient'

export const authService = {
  login: (email, password) =>
    apiClient.post('/auth/login', { email, password }).then((response) => response.data),

  register: (fullName, email, password) =>
    apiClient.post('/auth/register', { fullName, email, password }).then((response) => response.data),

  me: () => apiClient.get('/auth/me').then((response) => response.data),
}
