import apiClient from './apiClient'

/** GET is public; create, update and delete need an Organiser or Super Admin. */
export const categoryService = {
  list: () => apiClient.get('/categories').then((response) => response.data),
  create: (payload) => apiClient.post('/categories', payload).then((response) => response.data),
  update: (id, payload) => apiClient.put(`/categories/${id}`, payload).then((response) => response.data),
  remove: (id) => apiClient.delete(`/categories/${id}`),
}
