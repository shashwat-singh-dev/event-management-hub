import apiClient from './apiClient'
import { cleanParams } from './params'

/** Organiser / admin calls for events. Every call maps to an endpoint that exists on the backend. */
export const manageEventService = {
  // GET /api/events/manage (organisers see their own events, a Super Admin sees all)
  list: (params) => apiClient.get('/events/manage', { params: cleanParams(params) }).then((response) => response.data),
  create: (payload) => apiClient.post('/events', payload).then((response) => response.data),
  update: (id, payload) => apiClient.put(`/events/${id}`, payload).then((response) => response.data),
  publish: (id) => apiClient.post(`/events/${id}/publish`).then((response) => response.data),
  unpublish: (id) => apiClient.post(`/events/${id}/unpublish`).then((response) => response.data),
  complete: (id) => apiClient.post(`/events/${id}/complete`).then((response) => response.data),
  cancel: (id) => apiClient.post(`/events/${id}/cancel`).then((response) => response.data),
  remove: (id) => apiClient.delete(`/events/${id}`),
}
