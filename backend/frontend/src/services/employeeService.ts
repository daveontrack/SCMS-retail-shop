import { api } from '../lib/api'

export const employeeService = {
  list: () => api.get('/api/employees'),
  get: (id: string) => api.get(`/api/employees/${id}`),
  create: (body: unknown) => api.post('/api/employees', body),
  update: (id: string, body: unknown) => api.put(`/api/employees/${id}`, body),
  toggleStatus: (id: string) => api.patch(`/api/employees/${id}/status`),
}