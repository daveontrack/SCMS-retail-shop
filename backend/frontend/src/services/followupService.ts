import { api } from '../lib/api'

export const followupService = {
  list: () => api.get('/api/followups'),
  get: (id: string) => api.get(`/api/followups/${id}`),
  create: (body: unknown) => api.post('/api/followups', body),
  update: (id: string, body: unknown) => api.put(`/api/followups/${id}`, body),
  delete: (id: string) => api.delete(`/api/followups/${id}`),
  byCustomer: (customerId: string) => api.get(`/api/followups/customer/${customerId}`),
  byStatus: (status: string) => api.get(`/api/followups/status/${status}`),
  byAssignedTo: (userId: string) => api.get(`/api/followups/assigned-to/${userId}`),
}