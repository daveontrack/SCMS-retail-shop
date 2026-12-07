import { api } from '../lib/api'

export const saleService = {
  list: () => api.get('/api/sales'),
  get: (id: string) => api.get(`/api/sales/${id}`),
  create: (body: unknown) => api.post('/api/sales', body),
  addItem: (id: string, body: unknown) => api.post(`/api/sales/${id}/items`, body),
  removeItem: (id: string, body: unknown) => api.post(`/api/sales/${id}/items/remove`, body),
  complete: (id: string) => api.post(`/api/sales/${id}/complete`),
  cancel: (id: string, body: unknown) => api.post(`/api/sales/${id}/cancel`, body),
  payment: (id: string, body: unknown) => api.post(`/api/sales/${id}/payments`, body),
  receipt: (id: string) => api.get(`/api/sales/${id}/receipt`),
}