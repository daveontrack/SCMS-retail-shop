import { api } from '../lib/api'

export const supplierService = {
  list: () => api.get('/api/suppliers'),
  get: (id: string) => api.get(`/api/suppliers/${id}`),
  create: (body: unknown) => api.post('/api/suppliers', body),
  update: (id: string, body: unknown) => api.put(`/api/suppliers/${id}`, body),
}