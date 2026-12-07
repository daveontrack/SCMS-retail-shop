import { api } from '../lib/api'

export const purchaseService = {
  listOrders: () => api.get('/api/purchaseorders'),
  getOrder: (id: string) => api.get(`/api/purchaseorders/${id}`),
  createOrder: (body: unknown) => api.post('/api/purchaseorders', body),
  updateOrder: (id: string, body: unknown) => api.put(`/api/purchaseorders/${id}`, body),
  addItem: (id: string, body: unknown) => api.post(`/api/purchaseorders/${id}/items`, body),
  removeItem: (id: string, itemId: string) => api.post(`/api/purchaseorders/${id}/items/remove`, undefined, { query: { itemId } }),
  submit: (id: string) => api.post(`/api/purchaseorders/${id}/submit`),
  cancel: (id: string, body: unknown) => api.post(`/api/purchaseorders/${id}/cancel`, body),
  listReceipts: () => api.get('/api/purchasereceipts'),
  getReceipt: (id: string) => api.get(`/api/purchasereceipts/${id}`),
  createReceipt: (body: unknown) => api.post('/api/purchasereceipts', body),
  postReceipt: (id: string) => api.post(`/api/purchasereceipts/${id}/post-receive`),
}