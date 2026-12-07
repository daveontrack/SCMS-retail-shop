import { api } from '../lib/api'

export const productService = {
  list: () => api.get('/api/products'),
  get: (id: string) => api.get(`/api/products/${id}`),
  search: (searchTerm: string) => api.get('/api/products/search', { query: { searchTerm } }),
  create: (body: unknown) => api.post('/api/products', body),
  update: (id: string, body: unknown) => api.put(`/api/products/${id}`, body),
  toggleStatus: (id: string) => api.patch(`/api/products/${id}/status`),
}