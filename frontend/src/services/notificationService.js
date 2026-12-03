import apiClient from './apiClient'
import { cleanParams } from './params'

export const notificationService = {
  list: (params) => apiClient.get('/notifications', { params: cleanParams(params) }).then((response) => response.data),
  unreadCount: () => apiClient.get('/notifications/unread-count').then((response) => response.data),
  markRead: (id) => apiClient.post(`/notifications/${id}/read`),
  markAllRead: () => apiClient.post('/notifications/read-all'),
}

/** Tells the bell in the top bar to refresh its unread count. */
export function announceNotificationChange() {
  window.dispatchEvent(new Event('ems:notifications-changed'))
}
