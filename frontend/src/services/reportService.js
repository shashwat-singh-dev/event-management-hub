import apiClient from './apiClient'

/** Organiser / Super Admin reporting. Organisers only see their own events' numbers. */
export const reportService = {
  dashboard: () => apiClient.get('/dashboard/organiser').then((response) => response.data),
  eventReport: ({ id }) => apiClient.get(`/events/${id}/report`).then((response) => response.data),
  /** Downloads the participant list as a CSV file in the browser. */
  async downloadParticipants(id) {
    const response = await apiClient.get(`/events/${id}/participants/export`, { responseType: 'blob' })
    const url = URL.createObjectURL(response.data)
    const link = document.createElement('a')
    link.href = url
    link.download = `participants-event-${id}.csv`
    document.body.appendChild(link)
    link.click()
    link.remove()
    URL.revokeObjectURL(url)
  },
}
