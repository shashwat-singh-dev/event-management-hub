import apiClient from './apiClient'
import { cleanParams } from './params'

/** Organiser / Super Admin. Organisers can only reach events they own. */
export const participantService = {
  // GET /api/events/{id}/participants  (status: Confirmed | Cancelled, search, page, pageSize)
  list: ({ id, ...params }) => apiClient.get(`/events/${id}/participants`, { params: cleanParams(params) }).then((response) => response.data),
  // PUT /api/events/{id}/attendance  body: { items: [{ bookingId, status: 'Present' | 'Absent' }] }
  markAttendance: (id, bookingIds, status) =>
    apiClient.put(`/events/${id}/attendance`, { items: bookingIds.map((bookingId) => ({ bookingId, status })) }).then((response) => response.data),
}
