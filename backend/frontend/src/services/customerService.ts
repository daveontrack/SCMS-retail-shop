import { api } from '../lib/api'

export const customerService = {
  list: () => api.get('/api/customers'),
  get: (id: string) => api.get(`/api/customers/${id}`),
  create: (body: unknown) => api.post('/api/customers', body),
  update: (id: string, body: unknown) => api.put(`/api/customers/${id}`, body),
  followUps: (id: string) => api.get(`/api/customers/${id}/follow-ups`),
}