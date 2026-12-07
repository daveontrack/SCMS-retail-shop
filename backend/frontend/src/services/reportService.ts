import { api } from '../lib/api'

export const reportService = {
  dailySales: (date: string) => api.get(`/api/reports/daily-sales/${date}`),
  dailySalesRange: (startDate: string, endDate: string) =>
    api.get('/api/reports/daily-sales', { query: { startDate, endDate } }),
  summary: (period: string) => api.get(`/api/reports/summary/${period}`),
  paymentSummary: () => api.get('/api/reports/payment-summary'),
  productSales: () => api.get('/api/reports/product-sales'),
  currentStock: () => api.get('/api/reports/current-stock-report'),
  dashboard: () => api.get('/api/dashboard/summary'),
}