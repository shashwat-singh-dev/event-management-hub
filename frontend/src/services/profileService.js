import apiClient from './apiClient'

export const profileService = {
  get: () => apiClient.get('/profile').then((response) => response.data),
  update: (body) => apiClient.put('/profile', body).then((response) => response.data),
  changePassword: (body) => apiClient.post('/profile/change-password', body),
}
