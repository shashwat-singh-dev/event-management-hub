import apiClient from './apiClient'
import { cleanParams } from './params'

export const eventService = {
  list: (params) => apiClient.get('/events', { params: cleanParams(params) }).then((response) => response.data),
  get: ({ id }) => apiClient.get(`/events/${id}`).then((response) => response.data),
  categories: () => apiClient.get('/categories').then((response) => response.data),
}
