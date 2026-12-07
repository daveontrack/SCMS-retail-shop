/**
 * Adapters between backend DTOs and the frontend's `Row` / `Sale` shapes.
 *
 * The frontend stores all master data as `Row = Record<string, string>` keyed
 * by a string `id`. Backend entities use GUIDs. These functions convert in both
 * directions so the existing pages (which consume `app.db`, `app.sales`,
 * `app.logs`, etc.) keep working unchanged while the data is sourced from the
 * real API.
 */

import type { Row, Sale, SaleLineItem, SalePayment } from '../types'
import type {
  ProductDto,
  CategoryDto,
  CustomerDto,
  SupplierDto,
  EmployeeDto,
  SaleDto,
  PaymentDto,
  SaleItemDto,
  StockMovementDto,
  StockLevelDto,
  AdjustmentResultDto,
  FollowUpDto,
  CustomerFeedbackDto,
  LoyaltyDiscountDto,
  PurchaseOrderDto,
  PurchaseOrderItemDto,
  PurchaseReceiptDto,
  PurchaseReceiptItemDto,
  DashboardSummaryDto,
} from './apiService'

export function purchaseOrderDtoToRow(dto: PurchaseOrderDto): Row[] {
  return dto.items.map((item) => ({
    id: item.purchaseOrderItemId,
    PurchaseOrderId: dto.purchaseOrderId,
    Order: dto.orderNumber,
    Supplier: dto.supplierName ?? '',
    Product: item.productId,
    Quantity: String(item.quantityOrdered),
    'Unit Price': String(item.unitCost),
    Subtotal: String(item.lineTotal),
    Received: String(item.quantityReceived),
    Status: dto.orderStatus,
    Date: dto.createdAt,
  }))
}

// ---------------------------------------------------------------------------
// Backend DTO -> frontend Row
// ---------------------------------------------------------------------------

export function productDtoToRow(dto: ProductDto): Row {
  return {
    id: dto.productId,
    Status: dto.isActive ? 'Active' : 'Inactive',
    Name: dto.productName,
    SKU: dto.sku,
    Category: dto.categoryName ?? '',
    Unit: dto.unit,
    Cost: String(Math.round(dto.sellingPrice * 0.8)), // placeholder cost
    Price: String(dto.sellingPrice),
    Stock: String(dto.currentStock),
  }
}

export function categoryDtoToRow(dto: CategoryDto): Row {
  return {
    id: dto.categoryId,
    Name: dto.categoryName,
    Description: dto.description ?? '',
  }
}

export function customerDtoToRow(dto: CustomerDto): Row {
  return {
    id: dto.customerId,
    Name: dto.fullName,
    Phone: dto.phone ?? '',
    'Loyalty %': '0',
    Feedback: dto.notes ?? '',
    'Follow-up': '',
    'Follow-up Status': '',
  }
}

export function supplierDtoToRow(dto: SupplierDto): Row {
  return {
    id: dto.supplierId,
    Name: dto.supplierName,
    Phone: dto.phone ?? '',
    Email: dto.email ?? '',
    Address: dto.address ?? '',
  }
}

export function employeeDtoToRow(dto: EmployeeDto): Row {
  return {
    id: dto.userId,
    Name: dto.fullName,
    Username: dto.username,
    Password: '',
    Role: dto.roleName ?? '',
    Status: dto.isActive ? 'Active' : 'Inactive',
  }
}

export function saleDtoToSale(dto: SaleDto): Sale {
  return {
    id: dto.saleId,
    customer: dto.customerName ?? 'Walk-in customer',
    customerId: dto.customerId ?? '',
    method: dto.payments.map((p) => p.paymentMethod).join(', ') || 'Cash',
    total: dto.totalAmount,
    date: dto.createdAt,
    status: (dto.saleStatus as Sale['status']) ?? 'Completed',
    lineItems: dto.items.map((i) => ({
      productId: i.productId,
      quantity: i.quantity,
      unitPrice: i.unitPrice,
      lineTotal: i.lineTotal,
    })),
    cart: Object.fromEntries(
      dto.items.map((i) => [i.productId, i.quantity])
    ),
    discount: dto.discountAmount,
    amountPaid: dto.payments.reduce((n, p) => n + p.amount, 0),
    payments: dto.payments.map((p) => ({
      method: p.paymentMethod,
      amount: p.amount,
      reference: p.referenceNumber ?? '',
    })),
    items: dto.items.map((i) => `${i.quantity} × ${i.productName ?? i.productId} — $${i.lineTotal}`),
  } as Sale
}

// ---------------------------------------------------------------------------
// frontend Row -> backend create/update requests
// ---------------------------------------------------------------------------

export function rowToCreateProductRequest(row: Row, categoryId: string): ProductDto {
  // Returned shape used loosely as a create request; the API service
  // expects CreateProductRequest. Build that explicitly instead.
  throw new Error('Use rowToCreateProductRequestBody')
}

export function rowToCreateProductRequestBody(row: Row, categoryId: string) {
  return {
    categoryId,
    sku: row.SKU || '',
    productName: row.Name || '',
    description: row.Description || undefined,
    sellingPrice: Number(row.Price) || 0,
    reorderLevel: 5,
    isActive: row.Status === 'Active',
    unit: row.Unit || 'piece',
    currentStock: Number(row.Stock) || 0,
  }
}

export function rowToUpdateProductRequestBody(row: Row, categoryId: string) {
  return {
    productId: row.id,
    categoryId,
    sku: row.SKU || '',
    productName: row.Name || '',
    description: row.Description || undefined,
    sellingPrice: Number(row.Price) || 0,
    unit: row.Unit || 'piece',
    reorderLevel: 5,
    currentStock: Number(row.Stock) || 0,
    isActive: row.Status === 'Active',
  }
}

export function rowToCreateCategoryRequestBody(row: Row) {
  return {
    categoryName: row.Name || '',
    description: row.Description || undefined,
    isActive: true,
  }
}

export function rowToUpdateCategoryRequestBody(row: Row) {
  return {
    categoryId: row.id,
    categoryName: row.Name || '',
    description: row.Description || undefined,
  }
}

export function rowToCreateCustomerRequestBody(row: Row) {
  return {
    fullName: row.Name || '',
    phone: row.Phone || undefined,
    email: undefined,
    address: row.Address || undefined,
    notes: row.Feedback || undefined,
    isActive: true,
  }
}

export function rowToUpdateCustomerRequestBody(row: Row) {
  return {
    customerId: row.id,
    fullName: row.Name || '',
    phone: row.Phone || undefined,
    email: undefined,
    address: row.Address || undefined,
    notes: row.Feedback || undefined,
    isActive: true,
  }
}

export function rowToCreateSupplierRequestBody(row: Row) {
  return {
    supplierName: row.Name || '',
    contactPerson: undefined,
    phone: row.Phone || undefined,
    email: row.Email || undefined,
    address: row.Address || undefined,
    isActive: true,
  }
}

export function rowToUpdateSupplierRequestBody(row: Row) {
  return {
    supplierId: row.id,
    supplierName: row.Name || '',
    contactPerson: undefined,
    phone: row.Phone || undefined,
    email: row.Email || undefined,
    address: row.Address || undefined,
    isActive: true,
  }
}

export function rowToCreateEmployeeRequestBody(row: Row, roleId: string) {
  return {
    username: row.Username || '',
    password: row.Password || 'Demo123!',
    fullName: row.Name || '',
    roleId,
    phone: row.Phone || undefined,
    email: row.Email || undefined,
    isActive: row.Status === 'Active',
  }
}

export function rowToUpdateEmployeeRequestBody(row: Row, roleId: string) {
  return {
    userId: row.id,
    username: row.Username || '',
    password: row.Password || 'Demo123!',
    fullName: row.Name || '',
    roleId,
    phone: row.Phone || undefined,
    email: row.Email || undefined,
    isActive: row.Status === 'Active',
  }
}

// ---------------------------------------------------------------------------
// frontend Row lists -> backend DTO lists (for dropdown options)
// ---------------------------------------------------------------------------

export function rowsToOptions(rows: Row[], valueKey: string, labelKey: string) {
  return rows.map((r) => [r[valueKey], r[labelKey] ?? ''] as [string, string])
}

// ---------------------------------------------------------------------------
// Inventory / stock helpers
// ---------------------------------------------------------------------------

export function stockLevelToRow(dto: StockLevelDto): Row {
  return {
    id: dto.productId,
    Name: dto.productName,
    SKU: dto.sku,
    Category: dto.categoryName ?? '',
    Unit: 'piece',
    Stock: String(dto.currentStock),
    Status: dto.isLowStock ? 'Low stock' : 'In stock',
  }
}

// ---------------------------------------------------------------------------
// Backend DTO arrays -> frontend db table arrays
// ---------------------------------------------------------------------------

export function toDbTable(
  products?: ProductDto[],
  categories?: CategoryDto[],
  customers?: CustomerDto[],
  suppliers?: SupplierDto[],
  employees?: EmployeeDto[],
  purchaseOrders?: PurchaseOrderDto[]
): Record<string, Row[]> {
  const db: Record<string, Row[]> = {}
  if (products) db.Products = products.map(productDtoToRow)
  if (categories) db.Categories = categories.map(categoryDtoToRow)
  if (customers) db.Customers = customers.map(customerDtoToRow)
  if (suppliers) db.Suppliers = suppliers.map(supplierDtoToRow)
  if (employees) db.Employees = employees.map(employeeDtoToRow)
  if (purchaseOrders) {
    db.Purchases = purchaseOrders.flatMap(purchaseOrderDtoToRow)
  }
  return db
}
