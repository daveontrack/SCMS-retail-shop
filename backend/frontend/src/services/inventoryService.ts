import { api } from '../lib/api'

export const inventoryService = {
  movements: (productId?: string, movementType?: string) =>
    api.get('/api/inventory', { query: { productId, movementType } }),
  currentStock: (productId: string) => api.get(`/api/inventory/${productId}/current-stock`),
  adjust: (productId: string, quantityChange: number, reason: string) =>
    api.post('/api/inventory/adjustment', undefined, { query: { productId, quantityChange, reason } }),
  listReconciliations: () => api.get('/api/stockreconciliations'),
  getReconciliation: (id: string) => api.get(`/api/stockreconciliations/${id}`),
  createReconciliation: (body: unknown) => api.post('/api/stockreconciliations', body),
  postReconciliation: (id: string) => api.post(`/api/stockreconciliations/${id}/post`),
}