/**
 * API service layer for SCMS backend integration.
 *
 * Wraps the `api` fetch client with typed functions for every backend
 * controller endpoint. Data shapes mirror the backend DTOs in
 * `backend/SCMS.Application/DTOs/Dtos.cs` and `AuthDtos.cs`.
 *
 * IDs are transported as strings (the frontend `Row` type uses string ids);
 * backend GUIDs are converted to/from strings at the adapter boundary.
 */

import { api } from './api'

export const API_PATHS = {
  auth: {
    login: '/api/auth/login',
    me: '/api/auth/me',
    changePassword: '/api/auth/change-password',
  },
  dashboard: {
    summary: '/api/dashboard/summary',
  },
  products: '/api/products',
  categories: '/api/categories',
  customers: '/api/customers',
  suppliers: '/api/suppliers',
  employees: '/api/employees',
  sales: '/api/sales',
  inventory: '/api/inventory',
  purchaseOrders: '/api/purchaseorders',
  purchaseReceipts: '/api/purchasereceipts',
  reports: {
    dailySales: (date: string) => `/api/reports/daily-sales/${date}`,
    dailySalesRange: (start: string, end: string) =>
      `/api/reports/daily-sales?startDate=${start}&endDate=${end}`,
    summary: (period: string) => `/api/reports/summary/${period}`,
    paymentSummary: '/api/reports/payment-summary',
    productSales: '/api/reports/product-sales',
    currentStockReport: '/api/reports/current-stock-report',
  },
  auditLogs: '/api/auditlogs',
  customerFeedback: '/api/customerfeedback',
  followUps: '/api/followups',
  loyaltyDiscounts: '/api/loyaltydiscounts',
  stockReconciliations: '/api/stockreconciliations',
} as const

// ---------------------------------------------------------------------------
// Backend DTO shape declarations (mirror SCMS.Application.DTOs)
// ---------------------------------------------------------------------------

export interface AuthUserDto {
  userId: string
  username: string
  fullName: string
  roleName: string | null
}

export interface AuthResponse {
  accessToken: string
  tokenType: string
  expiresAt: string
  user: AuthUserDto
}

export interface ProductDto {
  productId: string
  categoryId: string
  categoryName?: string
  sku: string
  productName: string
  description?: string
  sellingPrice: number
  reorderLevel: number
  currentStock: number
  unit: string
  isActive: boolean
  createdAt: string
  updatedAt: string
}

export interface CreateProductRequest {
  categoryId: string
  sku: string
  productName: string
  description?: string
  sellingPrice: number
  reorderLevel: number
  isActive?: boolean
  unit: string
  currentStock: number
}

export interface UpdateProductRequest {
  productId: string
  categoryId: string
  sku: string
  productName: string
  description?: string
  sellingPrice: number
  unit: string
  reorderLevel: number
  currentStock: number
  isActive: boolean
}

export interface CategoryDto {
  categoryId: string
  categoryName: string
  description?: string
  isActive: boolean
  createdAt: string
}

export interface CreateCategoryRequest {
  categoryName: string
  description?: string
  isActive?: boolean
}

export interface UpdateCategoryRequest {
  categoryId: string
  categoryName: string
  description?: string
}

export interface CustomerDto {
  customerId: string
  fullName: string
  phone?: string
  email?: string
  address?: string
  notes?: string
  isActive: boolean
  createdAt: string
}

export interface CreateCustomerRequest {
  fullName: string
  phone?: string
  email?: string
  address?: string
  notes?: string
  isActive?: boolean
}

export interface UpdateCustomerRequest {
  customerId: string
  fullName: string
  phone?: string
  email?: string
  address?: string
  notes?: string
  isActive: boolean
}

export interface SupplierDto {
  supplierId: string
  supplierName: string
  contactPerson?: string
  phone?: string
  email?: string
  address?: string
  isActive: boolean
  createdAt: string
}

export interface CreateSupplierRequest {
  supplierName: string
  contactPerson?: string
  phone?: string
  email?: string
  address?: string
  isActive?: boolean
}

export interface UpdateSupplierRequest {
  supplierId: string
  supplierName: string
  contactPerson?: string
  phone?: string
  email?: string
  address?: string
  isActive: boolean
}

export interface EmployeeDto {
  userId: string
  roleId: string
  roleName?: string
  username: string
  fullName: string
  phone?: string
  email?: string
  isActive: boolean
  createdAt: string
  updatedAt: string
}

export interface CreateEmployeeRequest {
  username: string
  password: string
  fullName: string
  roleId: string
  phone?: string
  email?: string
  isActive?: boolean
}

export interface UpdateEmployeeRequest extends CreateEmployeeRequest {
  userId: string
}

export interface SaleItemDto {
  saleItemId: string
  productId: string
  productName?: string
  quantity: number
  unitPrice: number
  lineTotal: number
  createdAt: string
}

export interface PaymentDto {
  paymentId: string
  paymentMethod: string
  amount: number
  paymentStatus: string
  referenceNumber?: string
  paidAt: string
  recordedBy: string
  recordedByName?: string
  notes?: string
}

export interface SaleDto {
  saleId: string
  saleNumber: string
  customerId?: string
  customerName?: string
  cashierId: string
  cashierName?: string
  loyaltyDiscountId?: string
  saleStatus: string
  subtotal: number
  discountAmount: number
  totalAmount: number
  createdAt: string
  completedAt?: string
  cancelledAt?: string
  cancellationReason?: string
  items: SaleItemDto[]
  payments: PaymentDto[]
}

export interface CreateSaleRequest {
  customerId?: string
  loyaltyDiscountId?: string
  items: CreateSaleItemRequest[]
}

export interface CreateSaleItemRequest {
  productId: string
  quantity: number
  unitPrice: number
}

export interface CreatePaymentRequest {
  paymentMethod: string
  amount: number
  referenceNumber?: string
  notes?: string
  recordedBy: string
}

export interface StockMovementDto {
  stockMovementId: string
  productId: string
  productName?: string
  movementType: string
  quantityChange: number
  referenceType?: string
  referenceId?: string
  recordedBy: string
  recordedByName?: string
  reason?: string
  createdAt: string
}

export interface StockLevelDto {
  productId: string
  productName: string
  sku: string
  categoryName?: string
  currentStock: number
  reorderLevel: number
  isLowStock: boolean
}

export interface AdjustmentResultDto {
  success: boolean
  newStock: number
  productName: string
  message: string
  errorMessage?: string
}

export interface CustomerFeedbackDto {
  feedbackId: string
  customerId: string
  customerName?: string
  recordedBy: string
  recordedByName?: string
  rating?: number
  feedbackText: string
  createdAt: string
}

export interface CreateCustomerFeedbackRequest {
  customerId: string
  rating?: number
  feedbackText: string
}

export interface FollowUpDto {
  followUpId: string
  customerId: string
  customerName?: string
  assignedTo?: string
  assignedToName?: string
  createdBy: string
  createdByName?: string
  subject: string
  description?: string
  dueAt?: string
  status: string
  completedAt?: string
  createdAt: string
}

export interface CreateFollowUpRequest {
  customerId: string
  assignedTo?: string
  subject: string
  description?: string
  dueAt?: string
  status?: string
}

export interface LoyaltyDiscountDto {
  discountId: string
  customerId?: string
  customerName?: string
  discountName: string
  discountType: string
  discountValue: number
  minimumPurchase: number
  isActive: boolean
  validFrom?: string
  validUntil?: string
}

export interface CreateLoyaltyDiscountRequest {
  customerId?: string
  discountName: string
  discountType: string
  discountValue: number
  minimumPurchase: number
  isActive?: boolean
  validFrom?: string
  validUntil?: string
}

export interface PurchaseOrderDto {
  purchaseOrderId: string
  orderNumber: string
  supplierId: string
  supplierName?: string
  createdBy: string
  createdByName?: string
  orderStatus: string
  orderDate: string
  expectedDate?: string
  notes?: string
  createdAt: string
  items: PurchaseOrderItemDto[]
  receipts: PurchaseReceiptDto[]
}

export interface PurchaseOrderItemDto {
  purchaseOrderItemId: string
  productId: string
  productName?: string
  quantityOrdered: number
  quantityReceived: number
  unitCost: number
  lineTotal: number
  createdAt: string
}

export interface CreatePurchaseOrderRequest {
  supplierId: string
  expectedDate?: string
  notes?: string
  items: CreatePurchaseOrderItemRequest[]
}

export interface CreatePurchaseOrderItemRequest {
  productId: string
  quantityOrdered: number
  unitCost: number
}

export interface PurchaseReceiptDto {
  purchaseReceiptId: string
  receiptNumber: string
  purchaseOrderId: string
  purchaseOrderNumber?: string
  receivedBy: string
  receivedByName?: string
  receivedAt: string
  notes?: string
  items: PurchaseReceiptItemDto[]
}

export interface PurchaseReceiptItemDto {
  purchaseReceiptItemId: string
  purchaseOrderItemId: string
  quantityReceived: number
  unitCost: number
}

export interface CreatePurchaseReceiptRequest {
  purchaseOrderId: string
  notes?: string
  items: CreatePurchaseReceiptItemRequest[]
}

export interface CreatePurchaseReceiptItemRequest {
  purchaseOrderItemId: string
  quantityReceived: number
  unitCost: number
}

export interface DashboardSummaryDto {
  totalRevenue: number
  totalTransactions: number
  activeProductCount: number
  lowStockProductCount: number
  recentSales?: SaleDto[]
}

// ---------------------------------------------------------------------------
// Auth
// ---------------------------------------------------------------------------

export async function apiLogin(
  username: string,
  password: string
): Promise<AuthResponse> {
  return api.post<AuthResponse>(API_PATHS.auth.login, {
    username,
    password,
  })
}

export async function apiMe(): Promise<AuthUserDto> {
  return api.get<AuthUserDto>(API_PATHS.auth.me)
}

export async function apiChangePassword(
  userId: string,
  currentPassword: string,
  newPassword: string
): Promise<void> {
  await api.post(API_PATHS.auth.changePassword, {
    currentPassword,
    newPassword,
    userId,
  })
}

// ---------------------------------------------------------------------------
// Products
// ---------------------------------------------------------------------------

export async function fetchProducts(): Promise<ProductDto[]> {
  return api.get<ProductDto[]>(API_PATHS.products)
}

export async function fetchProduct(id: string): Promise<ProductDto> {
  return api.get<ProductDto>(`${API_PATHS.products}/${id}`)
}

export async function createProduct(
  request: CreateProductRequest
): Promise<ProductDto> {
  return api.post<ProductDto>(API_PATHS.products, request)
}

export async function updateProduct(
  id: string,
  request: UpdateProductRequest
): Promise<void> {
  await api.put(`${API_PATHS.products}/${id}`, request)
}

export async function toggleProductStatus(id: string): Promise<void> {
  await api.patch(`${API_PATHS.products}/${id}/status`, undefined)
}

export async function searchProducts(searchTerm: string): Promise<ProductDto[]> {
  return api.get<ProductDto[]>(`${API_PATHS.products}/search`, {
    query: { searchTerm },
  })
}

// ---------------------------------------------------------------------------
// Categories
// ---------------------------------------------------------------------------

export async function fetchCategories(): Promise<CategoryDto[]> {
  return api.get<CategoryDto[]>(API_PATHS.categories)
}

export async function fetchCategory(id: string): Promise<CategoryDto> {
  return api.get<CategoryDto>(`${API_PATHS.categories}/${id}`)
}

export async function createCategory(
  request: CreateCategoryRequest
): Promise<CategoryDto> {
  return api.post<CategoryDto>(API_PATHS.categories, request)
}

export async function updateCategory(
  id: string,
  request: UpdateCategoryRequest
): Promise<void> {
  await api.put(`${API_PATHS.categories}/${id}`, request)
}

// ---------------------------------------------------------------------------
// Customers
// ---------------------------------------------------------------------------

export async function fetchCustomers(): Promise<CustomerDto[]> {
  return api.get<CustomerDto[]>(API_PATHS.customers)
}

export async function fetchCustomer(id: string): Promise<CustomerDto> {
  return api.get<CustomerDto>(`${API_PATHS.customers}/${id}`)
}

export async function createCustomer(
  request: CreateCustomerRequest
): Promise<CustomerDto> {
  return api.post<CustomerDto>(API_PATHS.customers, request)
}

export async function updateCustomer(
  id: string,
  request: UpdateCustomerRequest
): Promise<void> {
  await api.put(`${API_PATHS.customers}/${id}`, request)
}

export async function fetchCustomerFollowUps(
  customerId: string
): Promise<FollowUpDto[]> {
  return api.get<FollowUpDto[]>(`${API_PATHS.customers}/${customerId}/follow-ups`)
}

// ---------------------------------------------------------------------------
// Suppliers
// ---------------------------------------------------------------------------

export async function fetchSuppliers(): Promise<SupplierDto[]> {
  return api.get<SupplierDto[]>(API_PATHS.suppliers)
}

export async function fetchSupplier(id: string): Promise<SupplierDto> {
  return api.get<SupplierDto>(`${API_PATHS.suppliers}/${id}`)
}

export async function createSupplier(
  request: CreateSupplierRequest
): Promise<SupplierDto> {
  return api.post<SupplierDto>(API_PATHS.suppliers, request)
}

export async function updateSupplier(
  id: string,
  request: UpdateSupplierRequest
): Promise<void> {
  await api.put(`${API_PATHS.suppliers}/${id}`, request)
}

// ---------------------------------------------------------------------------
// Employees
// ---------------------------------------------------------------------------

export async function fetchEmployees(): Promise<EmployeeDto[]> {
  return api.get<EmployeeDto[]>(API_PATHS.employees)
}

export async function fetchEmployee(id: string): Promise<EmployeeDto> {
  return api.get<EmployeeDto>(`${API_PATHS.employees}/${id}`)
}

export async function createEmployee(
  request: CreateEmployeeRequest
): Promise<EmployeeDto> {
  return api.post<EmployeeDto>(API_PATHS.employees, request)
}

export async function updateEmployee(
  id: string,
  request: UpdateEmployeeRequest
): Promise<void> {
  await api.put(`${API_PATHS.employees}/${id}`, request)
}

export async function toggleEmployeeStatus(id: string): Promise<void> {
  await api.patch(`${API_PATHS.employees}/${id}/status`, undefined)
}

// ---------------------------------------------------------------------------
// Sales
// ---------------------------------------------------------------------------

export async function fetchSales(): Promise<SaleDto[]> {
  return api.get<SaleDto[]>(API_PATHS.sales)
}

export async function fetchSale(id: string): Promise<SaleDto> {
  return api.get<SaleDto>(`${API_PATHS.sales}/${id}`)
}

export async function createSale(
  request: CreateSaleRequest
): Promise<SaleDto> {
  return api.post<SaleDto>(API_PATHS.sales, request)
}

export async function addSaleItem(
  saleId: string,
  request: CreateSaleItemRequest
): Promise<SaleDto> {
  return api.post<SaleDto>(`${API_PATHS.sales}/${saleId}/items`, request)
}

export async function removeSaleItem(
  saleId: string,
  saleItemId: string
): Promise<SaleDto> {
  return api.post<SaleDto>(
    `${API_PATHS.sales}/${saleId}/items/remove`,
    { saleItemId }
  )
}

export async function completeSale(id: string): Promise<SaleDto> {
  return api.post<SaleDto>(`${API_PATHS.sales}/${id}/complete`, undefined)
}

export async function cancelSale(
  id: string,
  reason?: string
): Promise<SaleDto> {
  return api.post<SaleDto>(`${API_PATHS.sales}/${id}/cancel`, { reason })
}

export async function recordPayment(
  saleId: string,
  request: CreatePaymentRequest
): Promise<SaleDto> {
  return api.post<SaleDto>(`${API_PATHS.sales}/${saleId}/payments`, request)
}

export async function fetchSaleReceipt(id: string) {
  return api.get(`${API_PATHS.sales}/${id}/receipt`)
}

// ---------------------------------------------------------------------------
// Inventory
// ---------------------------------------------------------------------------

export async function fetchStockMovements(
  productId?: string,
  movementType?: string
): Promise<StockMovementDto[]> {
  return api.get<StockMovementDto[]>(API_PATHS.inventory, {
    query: { productId, movementType },
  })
}

export async function fetchCurrentStock(
  productId: string
): Promise<StockLevelDto> {
  return api.get<StockLevelDto>(`${API_PATHS.inventory}/${productId}/current-stock`)
}

export async function recordInventoryAdjustment(
  productId: string,
  quantityChange: number,
  reason: string
): Promise<AdjustmentResultDto> {
  return api.post<AdjustmentResultDto>(
    `${API_PATHS.inventory}/adjustment`,
    undefined,
    { query: { productId, quantityChange, reason } }
  )
}

// ---------------------------------------------------------------------------
// Purchase Orders
// ---------------------------------------------------------------------------

export async function fetchPurchaseOrders(): Promise<PurchaseOrderDto[]> {
  return api.get<PurchaseOrderDto[]>(API_PATHS.purchaseOrders)
}

export async function fetchPurchaseOrder(id: string): Promise<PurchaseOrderDto> {
  return api.get<PurchaseOrderDto>(`${API_PATHS.purchaseOrders}/${id}`)
}

export async function createPurchaseOrder(
  request: CreatePurchaseOrderRequest
): Promise<PurchaseOrderDto> {
  return api.post<PurchaseOrderDto>(API_PATHS.purchaseOrders, request)
}

export async function updatePurchaseOrder(
  id: string,
  request: { notes?: string }
): Promise<PurchaseOrderDto> {
  return api.put<PurchaseOrderDto>(`${API_PATHS.purchaseOrders}/${id}`, request)
}

export async function addPurchaseOrderItem(
  orderId: string,
  request: CreatePurchaseOrderItemRequest
): Promise<PurchaseOrderDto> {
  return api.post<PurchaseOrderDto>(
    `${API_PATHS.purchaseOrders}/${orderId}/items`,
    request
  )
}

export async function removePurchaseOrderItem(
  orderId: string,
  itemId: string
): Promise<PurchaseOrderDto> {
  return api.delete<PurchaseOrderDto>(
    `${API_PATHS.purchaseOrders}/${orderId}/items/${itemId}`
  )
}

export async function submitPurchaseOrder(id: string): Promise<PurchaseOrderDto> {
  return api.post<PurchaseOrderDto>(
    `${API_PATHS.purchaseOrders}/${id}/submit`,
    undefined
  )
}

export async function cancelPurchaseOrder(
  id: string,
  reason?: string
): Promise<PurchaseOrderDto> {
  return api.post<PurchaseOrderDto>(
    `${API_PATHS.purchaseOrders}/${id}/cancel`,
    { reason }
  )
}

// ---------------------------------------------------------------------------
// Purchase Receipts
// ---------------------------------------------------------------------------

export async function fetchPurchaseReceipts(): Promise<PurchaseReceiptDto[]> {
  return api.get<PurchaseReceiptDto[]>(API_PATHS.purchaseReceipts)
}

export async function fetchPurchaseReceipt(id: string): Promise<PurchaseReceiptDto> {
  return api.get<PurchaseReceiptDto>(`${API_PATHS.purchaseReceipts}/${id}`)
}

export async function createPurchaseReceipt(
  request: CreatePurchaseReceiptRequest
): Promise<PurchaseReceiptDto> {
  return api.post<PurchaseReceiptDto>(API_PATHS.purchaseReceipts, request)
}

export async function postPurchaseReceipt(
  id: string
): Promise<PurchaseReceiptDto> {
  return api.post<PurchaseReceiptDto>(
    `${API_PATHS.purchaseReceipts}/${id}/post-receive`,
    undefined
  )
}

// ---------------------------------------------------------------------------
// Reports
// ---------------------------------------------------------------------------

export async function fetchDashboardSummary(): Promise<DashboardSummaryDto> {
  return api.get<DashboardSummaryDto>(API_PATHS.dashboard.summary)
}

export async function fetchDailySales(date: string) {
  return api.get(API_PATHS.reports.dailySales(date))
}

export async function fetchDailySalesRange(start: string, end: string) {
  return api.get(API_PATHS.reports.dailySalesRange(start, end))
}

export async function fetchSalesSummary(period: string) {
  return api.get(API_PATHS.reports.summary(period))
}

export async function fetchPaymentSummary() {
  return api.get(API_PATHS.reports.paymentSummary)
}

export async function fetchProductSales() {
  return api.get(API_PATHS.reports.productSales)
}

export async function fetchCurrentStockReport() {
  return api.get(API_PATHS.reports.currentStockReport)
}

// ---------------------------------------------------------------------------
// Audit Logs
// ---------------------------------------------------------------------------

export async function fetchAuditLogs(params?: {
  page?: number
  pageSize?: number
  action?: string
  entityType?: string
  actorUserId?: string
  startDate?: string
  endDate?: string
}) {
  return api.get(API_PATHS.auditLogs, { query: params })
}

// ---------------------------------------------------------------------------
// Customer Feedback
// ---------------------------------------------------------------------------

export async function fetchCustomerFeedback(): Promise<CustomerFeedbackDto[]> {
  return api.get<CustomerFeedbackDto[]>(API_PATHS.customerFeedback)
}

export async function createCustomerFeedback(
  request: CreateCustomerFeedbackRequest
): Promise<CustomerFeedbackDto> {
  return api.post<CustomerFeedbackDto>(API_PATHS.customerFeedback, request)
}

export async function fetchCustomerFeedbackByCustomer(
  customerId: string
): Promise<CustomerFeedbackDto[]> {
  return api.get<CustomerFeedbackDto[]>(
    `${API_PATHS.customerFeedback}/customer/${customerId}`
  )
}

// ---------------------------------------------------------------------------
// Follow-ups
// ---------------------------------------------------------------------------

export async function fetchFollowUps(): Promise<FollowUpDto[]> {
  return api.get<FollowUpDto[]>(API_PATHS.followUps)
}

export async function createFollowUp(
  request: CreateFollowUpRequest
): Promise<FollowUpDto> {
  return api.post<FollowUpDto>(API_PATHS.followUps, request)
}

export async function updateFollowUp(
  id: string,
  request: CreateFollowUpRequest
): Promise<FollowUpDto> {
  return api.put<FollowUpDto>(`${API_PATHS.followUps}/${id}`, request)
}

export async function deleteFollowUp(id: string): Promise<void> {
  await api.delete(`${API_PATHS.followUps}/${id}`)
}

export async function fetchFollowUpsByCustomer(
  customerId: string
): Promise<FollowUpDto[]> {
  return api.get<FollowUpDto[]>(
    `${API_PATHS.followUps}/customer/${customerId}`
  )
}

export async function fetchFollowUpsByStatus(status: string): Promise<FollowUpDto[]> {
  return api.get<FollowUpDto[]>(`${API_PATHS.followUps}/status/${status}`)
}

export async function fetchFollowUpsDueBefore(date: string): Promise<FollowUpDto[]> {
  return api.get<FollowUpDto[]>(`${API_PATHS.followUps}/due-before/${date}`)
}

// ---------------------------------------------------------------------------
// Loyalty Discounts
// ---------------------------------------------------------------------------

export async function fetchLoyaltyDiscounts(): Promise<LoyaltyDiscountDto[]> {
  return api.get<LoyaltyDiscountDto[]>(API_PATHS.loyaltyDiscounts)
}

export async function fetchLoyaltyDiscount(id: string): Promise<LoyaltyDiscountDto> {
  return api.get<LoyaltyDiscountDto>(`${API_PATHS.loyaltyDiscounts}/${id}`)
}

export async function createLoyaltyDiscount(
  request: CreateLoyaltyDiscountRequest
): Promise<LoyaltyDiscountDto> {
  return api.post<LoyaltyDiscountDto>(API_PATHS.loyaltyDiscounts, request)
}

export async function updateLoyaltyDiscount(
  id: string,
  request: CreateLoyaltyDiscountRequest
): Promise<LoyaltyDiscountDto> {
  return api.put<LoyaltyDiscountDto>(`${API_PATHS.loyaltyDiscounts}/${id}`, request)
}

export async function activateLoyaltyDiscount(id: string): Promise<LoyaltyDiscountDto> {
  return api.post<LoyaltyDiscountDto>(`${API_PATHS.loyaltyDiscounts}/${id}/activate`, undefined)
}

export async function deactivateLoyaltyDiscount(id: string): Promise<LoyaltyDiscountDto> {
  return api.post<LoyaltyDiscountDto>(`${API_PATHS.loyaltyDiscounts}/${id}/deactivate`, undefined)
}

export async function fetchActiveLoyaltyDiscounts(
  includeInactive = false
): Promise<LoyaltyDiscountDto[]> {
  return api.get<LoyaltyDiscountDto[]>(`${API_PATHS.loyaltyDiscounts}/active`, {
    query: { includeInactive },
  })
}

export async function fetchValidForSale(
  productId: string,
  saleAmount: number
): Promise<LoyaltyDiscountDto[]> {
  return api.get<LoyaltyDiscountDto[]>(`${API_PATHS.loyaltyDiscounts}/valid-for-sale`, {
    query: { productId, saleAmount },
  })
}

// ---------------------------------------------------------------------------
// Stock Reconciliations
// ---------------------------------------------------------------------------

export async function fetchStockReconciliations() {
  return api.get(API_PATHS.stockReconciliations)
}

export async function createStockReconciliation(request: any) {
  return api.post(API_PATHS.stockReconciliations, request)
}

export async function postStockReconciliation(id: string) {
  return api.post(`${API_PATHS.stockReconciliations}/${id}/post`, undefined)
}
