import { api } from '../lib/api'

export const auditLogService = {
  list: () => api.get('/api/auditlogs'),
}