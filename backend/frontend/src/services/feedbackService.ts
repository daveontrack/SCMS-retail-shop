import { api } from '../lib/api'

export const feedbackService = {
  list: () => api.get('/api/customerfeedback'),
  get: (id: string) => api.get(`/api/customerfeedback/${id}`),
  create: (body: unknown) => api.post('/api/customerfeedback', body),
  byCustomer: (customerId: string) => api.get(`/api/customerfeedback/customer/${customerId}`),
  byRating: (rating: number) => api.get(`/api/customerfeedback/rating/${rating}`),
}