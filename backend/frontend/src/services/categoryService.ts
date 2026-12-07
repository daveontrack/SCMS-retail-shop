import { api } from '../lib/api'

export const categoryService = {
  list: () => api.get('/api/categories'),
  get: (id: string) => api.get(`/api/categories/${id}`),
  create: (body: unknown) => api.post('/api/categories', body),
  update: (id: string, body: unknown) => api.put(`/api/categories/${id}`, body),
}