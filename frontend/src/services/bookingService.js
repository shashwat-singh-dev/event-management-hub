import apiClient from './apiClient'
import { cleanParams } from './params'

export const bookingService = {
  book: (eventId) => apiClient.post(`/events/${eventId}/book`).then((response) => response.data),
  cancel: (bookingId) => apiClient.delete(`/bookings/${bookingId}`).then((response) => response.data),
  mine: (params) => apiClient.get('/bookings/mine', { params: cleanParams(params) }).then((response) => response.data),
  myStatus: ({ eventId }) => apiClient.get(`/events/${eventId}/my-status`).then((response) => response.data),

  joinWaitlist: (eventId) => apiClient.post(`/events/${eventId}/waitlist`).then((response) => response.data),
  leaveWaitlist: (eventId) => apiClient.delete(`/events/${eventId}/waitlist`),
  myWaitlist: () => apiClient.get('/waitlist/mine').then((response) => response.data),
}
