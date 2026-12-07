import { api } from '../lib/api'

export const loyaltyDiscountService = {
  list: () => api.get('/api/loyaltydiscounts'),
  get: (id: string) => api.get(`/api/loyaltydiscounts/${id}`),
  create: (body: unknown) => api.post('/api/loyaltydiscounts', body),
  update: (id: string, body: unknown) => api.put(`/api/loyaltydiscounts/${id}`, body),
  activate: (id: string) => api.post(`/api/loyaltydiscounts/${id}/activate`),
  deactivate: (id: string) => api.post(`/api/loyaltydiscounts/${id}/deactivate`),
  active: (includeInactive = false) => api.get('/api/loyaltydiscounts/active', { query: { includeInactive } }),
  validForSale: (productId: string, saleAmount: number) =>
    api.get('/api/loyaltydiscounts/valid-for-sale', { query: { productId, saleAmount } }),
}