import { useEffect, useRef, useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { access, badge, control, groups, methods, numeric, pageToPath, panel, pathToPage, primary, roles, schemas } from './constants'
import { day, money } from './utils'
import type { AppApi, Row, Sale } from './types'
import {
  apiMe,
  fetchProducts,
  fetchCategories,
  fetchCustomers,
  fetchSuppliers,
  fetchEmployees,
  fetchSales,
  fetchAuditLogs,
  fetchDashboardSummary,
  fetchDailySalesRange,
  createProduct,
  updateProduct,
  toggleProductStatus,
  createCategory,
  updateCategory,
  createCustomer,
  updateCustomer,
  fetchCustomerFollowUps,
  createSupplier,
  updateSupplier,
  createEmployee,
  updateEmployee,
  toggleEmployeeStatus,
  createSale,
  completeSale,
  cancelSale,
  recordPayment,
  addSaleItem,
  removeSaleItem,
  recordInventoryAdjustment,
  fetchCurrentStock,
  fetchPurchaseOrders,
  createPurchaseOrder,
  updatePurchaseOrder,
  addPurchaseOrderItem,
  removePurchaseOrderItem,
  submitPurchaseOrder,
  cancelPurchaseOrder,
  createPurchaseReceipt,
  postPurchaseReceipt,
  createCustomerFeedback,
  fetchCustomerFeedbackByCustomer,
  createFollowUp,
  updateFollowUp,
  deleteFollowUp,
  fetchFollowUpsByCustomer,
  fetchFollowUpsByStatus,
  fetchFollowUpsDueBefore,
  createLoyaltyDiscount,
  updateLoyaltyDiscount,
  activateLoyaltyDiscount,
  deactivateLoyaltyDiscount,
  fetchActiveLoyaltyDiscounts,
  fetchLoyaltyDiscounts,
  createStockReconciliation,
  postStockReconciliation,
} from './lib/apiService'
import {
  productDtoToRow,
  categoryDtoToRow,
  customerDtoToRow,
  supplierDtoToRow,
  employeeDtoToRow,
  saleDtoToSale,
  rowToCreateProductRequestBody,
  rowToUpdateProductRequestBody,
  rowToCreateCategoryRequestBody,
  rowToUpdateCategoryRequestBody,
  rowToCreateCustomerRequestBody,
  rowToUpdateCustomerRequestBody,
  rowToCreateSupplierRequestBody,
  rowToUpdateSupplierRequestBody,
  rowToCreateEmployeeRequestBody,
  rowToUpdateEmployeeRequestBody,
  rowsToOptions,
  toDbTable,
  purchaseOrderDtoToRow,
} from './lib/adapters'
import Icon from './components/Icon'
import Brand from './components/Brand'
import Sidebar from './components/layout/Sidebar'
import Header from './components/layout/Header'
import { LoginPage } from './pages/LoginPage'
import { DashboardPage } from './pages/DashboardPage'
import { ReportsSection } from './pages/ReportsSection'
import { SearchBarRow } from './pages/SearchBarRow'
import { CrudTable } from './pages/CrudTable'
import { AuditLogsPage } from './pages/AuditLogsPage'
import { InventoryPage } from './pages/InventoryPage'
import { PosPage } from './pages/PosPage'
import { SettingsPage } from './pages/SettingsPage'
import { useAuth } from './hooks/useAuth'

function App() {
  const { user, setUser, role, login, logout, loading: authLoading, isAuthenticated, me } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [page, setPage] = useState(() => pathToPage[window.location.pathname] || 'Dashboard')
  const [search, setSearch] = useState('')
  const [filter, setFilter] = useState('All')
  const [mobile, setMobile] = useState(false)
  const [range, setRange] = useState(7)
  const [from, setFrom] = useState(day(-6))
  const [to, setTo] = useState(day())
  const [notice, setNotice] = useState('')
  const [error, setError] = useState('')
  const [logs, setLogs] = useState<Row[]>([])
  const [db, setDb] = useState<Record<string, Row[]>>({})
  const [sales, setSales] = useState<Sale[]>([])
  const [cart, setCart] = useState<Record<string, number>>({})
  const [customer, setCustomer] = useState('')
  const [discount, setDiscount] = useState(0)
  const [loyaltyDiscountId, setLoyaltyDiscountId] = useState<string | undefined>(undefined)
  const [loyaltyDiscounts, setLoyaltyDiscounts] = useState<any[]>([])
  const [method, setMethod] = useState('Cash')
  const [reference, setReference] = useState('')
  const [receipt, setReceipt] = useState<Sale | null>(null)
  const [editingDraftId, setEditingDraftId] = useState('')
  const [paymentAmount, setPaymentAmount] = useState('')
  const [paymentEntries, setPaymentEntries] = useState<{ method: string; amount: string; reference: string }[]>([])
  const [edit, setEdit] = useState<{ table: string, row: Row } | null>(null)
  const [confirm, setConfirm] = useState<{ text: string, run: () => void } | null>(null)
  const [profile, setProfile] = useState<Row | null>(null)
  const [history, setHistory] = useState<Row | null>(null)
  const [alerts, setAlerts] = useState(false)
  const [initialized, setInitialized] = useState(false)
  const [dataLoaded, setDataLoaded] = useState(false)
  const [dataLoading, setDataLoading] = useState(false)
  const dialog = useRef<HTMLDialogElement>(null)
  const show = () => dialog.current?.showModal()
  const close = () => dialog.current?.close()

  // ------------------------------------------------------------------
  // Data loading from the real API (replaces initialDb / seedSales / initialLogs)
  // ------------------------------------------------------------------
  useEffect(() => {
    let cancelled = false
    async function loadInitialData() {
      if (cancelled) return
      setDataLoading(true)
      setError('')
      try {
        const [products, categories, customers, suppliers, employees, allSales, allPurchaseOrders, allLoyaltyDiscounts] =
          await Promise.all([
            fetchProducts(),
            fetchCategories(),
            fetchCustomers(),
            fetchSuppliers(),
            fetchEmployees(),
            fetchSales(),
            fetchPurchaseOrders(),
            fetchLoyaltyDiscounts(),
          ])
        if (cancelled) return
        setDb(toDbTable(products, categories, customers, suppliers, employees, allPurchaseOrders))
        setSales(allSales.map(saleDtoToSale))
        setLoyaltyDiscounts(allLoyaltyDiscounts)
        // Audit logs (Administrator-only endpoint; ignore failure for other roles)
        try {
          const logsResp = await fetchAuditLogs()
          const items = (logsResp as any)?.items ?? (Array.isArray(logsResp) ? logsResp : [])
          setLogs(items.map((a: any) => ({
            id: String(a.auditLogId || a.id || crypto.randomUUID()),
            Action: a.action || a.Action || '',
            Details: `${a.entityName || a.EntityName || ''} ${a.newValues || a.NewValues || ''}`.trim() || a.details || a.Details || '',
            Date: (a.createdAt || a.CreatedAt || new Date().toISOString()).slice(0, 10),
            Time: (a.createdAt || a.CreatedAt || new Date().toISOString()).slice(11, 16),
            Type: 'General',
            Entity: a.entityName || a.EntityName || '',
            Actor: a.actorUserId || a.ActorUserId || '—',
          })))
        } catch {
          // Audit logs are optional; proceed without them.
        }
        setDataLoaded(true)
      } catch (err) {
        if (!cancelled) setError('Unable to connect to the server. Make sure the backend is running.')
        setDataLoading(false)
      }
    }
    if (isAuthenticated && user && !initialized) {
      loadInitialData()
      setInitialized(true)
    }
    return () => { cancelled = true }
  }, [isAuthenticated, user, initialized])

  // Restore authentication on mount - check stored token
  useEffect(() => {
    const storedToken = localStorage.getItem('scms_access_token')
    if (storedToken) {
      // Validate token with backend
      me().then(success => {
        if (!success) {
          // Invalid token, clear and go to login
          logout()
          navigate('/login', { replace: true })
        }
      }).catch(() => {
        logout()
        navigate('/login', { replace: true })
      })
    } else if (!isAuthenticated) {
      // No token, go to login
      navigate('/login', { replace: true })
    }
  }, [me, logout, navigate])

  // Route protection - check role-based access
  useEffect(() => {
    const path = location.pathname
    if (!isAuthenticated) {
      if (path !== '/login') navigate('/login', { replace: true })
      return
    }
    if (path === '/' || path === '/login') {
      navigate('/dashboard', { replace: true })
      return
    }
    const pg = pathToPage[path]
    if (!pg) { navigate('/dashboard', { replace: true }); return }
    // Check role-based access
    const allowed = role === 'Administrator' || (access[role] || []).includes(pg)
    if (!allowed) {
      navigate('/dashboard', { replace: true })
      return
    }
    if (pg !== page) setPage(pg)
  }, [isAuthenticated, location.pathname, role, navigate, page])

  const record = (Action: string, Details: string, Type = 'General', Entity = '') => {
    setLogs(x => [{ id: crypto.randomUUID(), Action, Details, Date: day(), Time: new Date().toLocaleTimeString('en-ET', { hour: '2-digit', minute: '2-digit' }), Type, Entity, Actor: user ? user : 'walkin' }, ...x])
    setNotice(Action)
  }

  const put = async (table: string, row: Row) => {
    try {
      switch (table) {
        case 'Products': {
          const category = (db.Categories || []).find(c => c.Name === row.Category)
          await updateProduct(row.id, rowToUpdateProductRequestBody(row, category?.id ?? ''))
          break
        }
        case 'Categories':
          await updateCategory(row.id, rowToUpdateCategoryRequestBody(row))
          break
        case 'Customers':
          await updateCustomer(row.id, rowToUpdateCustomerRequestBody(row))
          break
        case 'Suppliers':
          await updateSupplier(row.id, rowToUpdateSupplierRequestBody(row))
          break
        case 'Employees':
          await updateEmployee(row.id, rowToUpdateEmployeeRequestBody(row, ''))
          break
        case 'Purchases':
          // Purchase order line items are managed through the purchase order API,
          // not through individual row updates. Refresh is handled by caller.
          break
        default:
          break
      }
      setDb(d => ({ ...d, [table]: d[table].some(r => r.id === row.id) ? d[table].map(r => r.id === row.id ? row : r) : [...d[table], row] }))
    } catch (err) {
      setError('Failed to save changes to the server.')
    }
  }

  const refreshPurchaseOrders = async () => {
    try {
      const allPurchaseOrders = await fetchPurchaseOrders()
      setDb(d => ({ ...d, Purchases: allPurchaseOrders.flatMap(purchaseOrderDtoToRow) }))
    } catch (err) {
      setError('Failed to refresh purchase orders.')
    }
  }

  const low = (db.Products || []).filter(p => p.Status === 'Active' && Number(p.Stock) <= 5)
  const account = user ? ((db.Employees || []).find(r => r.id === user && r.Status === 'Active') || undefined) : undefined
  const accountRole = account?.Role || ''

  // Navigate with role check
  const navigateWithCheck = (p: string) => { if (!allowed(p)) return; setPage(p); setSearch(''); setFilter('All'); setMobile(false); setError(''); const url = pageToPath[p]; if (url && location.pathname !== url) navigate(url) }
  const allowed = (p: string) => role === 'Administrator' || (access[role] || []).includes(p)

  const viewSales = sales
  const revenue = viewSales.reduce((n: number, s: Sale) => n + (s.total || 0), 0)
  // Cart and sale calculations (using db when available)
  const totalPaid = paymentEntries.reduce((n, p) => n + (Number(p.amount) || 0), 0)
  const items = (db.Products || []).filter(p => cart[p.id] > 0)
  const subtotal = items.reduce((n, p) => n + Number(p.Price) * cart[p.id], 0)
  const selected = (db.Customers || []).find(c => c.id === customer) || undefined

  // Loyalty discount: resolve the selected discount from backend-available discounts
  const loyaltyDiscount = loyaltyDiscounts.find(d => d.discountId === loyaltyDiscountId)
  const loyaltyPercent = loyaltyDiscount
    ? (loyaltyDiscount.discountType === 'percentage' ? loyaltyDiscount.discountValue : 0)
    : Number(selected?.['Loyalty %'] || 0)

  const total = subtotal * (1 - Math.min(100, discount + loyaltyPercent) / 100)

  async function checkout() {
    if (!items.length || items.some(p => p.Status !== 'Active' || cart[p.id] > Number(p.Stock))) { setNotice('Check item availability before checkout.'); return }
    const paymentList = paymentEntries.map(p => ({ method: p.method, amount: Number(p.amount), reference: p.reference?.trim() || undefined })).filter(p => Number.isFinite(p.amount) && p.amount > 0)
    const paid = paymentList.reduce((n, p) => n + p.amount, 0)
    if (!paymentList.length) { setError('Add at least one payment before completing the sale.'); return }
    if (paid < total) { setError('Total payment must cover the sale total before completing.'); return }
    try {
      const lineItems = items.map(p => ({ productId: p.id, quantity: cart[p.id], unitPrice: Number(p.Price), lineTotal: cart[p.id] * Number(p.Price) }))
      const created = await createSale({
        customerId: customer || undefined,
        loyaltyDiscountId: loyaltyDiscountId || undefined,
        items: lineItems.map(li => ({ productId: li.productId, quantity: li.quantity, unitPrice: li.unitPrice })),
      })
      // Record each payment
      for (const p of paymentList) {
        await recordPayment(created.saleId, {
          paymentMethod: p.method,
          amount: p.amount,
          referenceNumber: p.reference,
          recordedBy: user || '',
        })
      }
      await completeSale(created.saleId)
      // Update local state with the completed sale
      const sale: Sale = {
        id: created.saleId,
        customer: selected?.Name || 'Walk-in customer',
        customerId: customer,
        method: paymentList.map(p => p.method).join(', '),
        total,
        date: day(),
        reference: paymentList.map(p => p.reference).filter(Boolean).join(', ') || undefined,
        status: 'Completed',
        amountPaid: paid,
        discount: discount + loyaltyPercent,
        cart: { ...cart },
        lineItems,
        payments: paymentList,
        items: items.map(p => `${cart[p.id]} × ${p.Name} — ${money(cart[p.id] * Number(p.Price))}`),
      }
      setDb(d => ({ ...d, Products: d.Products.map(p => cart[p.id] ? { ...p, Stock: String(Number(p.Stock) - cart[p.id]) } : p) }))
      setSales(s => [sale, ...s])
      setCart({}); setCustomer(''); setDiscount(0); setLoyaltyDiscountId(undefined); setReference(''); setPaymentAmount(''); setEditingDraftId(''); record('Sale completed', `${sale.id} · ${money(total)}`, 'Stock'); setConfirm(null); setReceipt(sale)
    } catch (err) {
      setError('Unable to complete the sale. Please try again.')
    }
  }

  function saveDraft() {
    if (!items.length) { setNotice('Add products before saving a draft.'); return }
    const lineItems = items.map(p => ({ productId: p.id, quantity: cart[p.id], unitPrice: Number(p.Price), lineTotal: cart[p.id] * Number(p.Price) }))
    const saleId = editingDraftId || `SC-Draft-${crypto.randomUUID().slice(0, 8)}`
    const sale = { id: saleId, customer: selected?.Name || 'Walk-in customer', customerId: customer, method: paymentEntries.map(p => p.method).join(', ') || method, total, date: day(), reference: paymentEntries.map(p => p.reference).filter(Boolean).join(', ') || (method === 'Cash' ? undefined : reference), status: 'Draft' as const, discount: discount + loyaltyPercent, cart: { ...cart }, lineItems, payments: paymentEntries.map(p => ({ method: p.method, amount: Number(p.amount) || 0, reference: p.reference?.trim() || undefined })).filter(p => p.amount > 0), items: items.map(p => `${cart[p.id]} × ${p.Name} — ${money(cart[p.id] * Number(p.Price))}`) }
    setSales(s => editingDraftId ? s.map(x => x.id === editingDraftId ? sale : x) : [sale, ...s])
    setEditingDraftId(saleId)
    record('Sale draft saved', `${sale.id} · ${money(total)}`, 'General')
  }

  function reopenDraft(sale: Sale) {
    if (sale.status !== 'Draft') return
    const nextCart = sale.cart || Object.fromEntries((sale.lineItems || []).map(li => [li.productId, li.quantity]))
    setCart(nextCart)
    setCustomer(sale.customerId || (db.Customers || []).find(c => c.Name === sale.customer)?.id || '')
    setDiscount(sale.discount || 0)
    setLoyaltyDiscountId(undefined)
    setMethod(sale.method || 'Cash')
    setReference(sale.reference || '')
    setPaymentAmount(sale.amountPaid ? String(sale.amountPaid) : '')
    setPaymentEntries((sale.payments || []).map(p => ({ method: p.method, amount: String(p.amount), reference: p.reference || '' })))
    setEditingDraftId(sale.id)
    setNotice(`Draft ${sale.id} reopened.`)
  }

  async function save() {
    if (!edit) return
    const { table, row } = edit
    if (table === 'Inventory') {
      const p = (db.Products || []).find(p => p.id === row.Product)
      const q = Number(row.Quantity)
      const next = row.Mode === 'Reconcile' ? q : Number(p?.Stock) + q
      if (!p || p.Status !== 'Active' || !row.Quantity?.trim() || !Number.isSafeInteger(q) || next < 0) { setError('Enter a whole quantity that leaves stock at zero or above.'); return }
      if (!row.Reason?.trim()) { setError('A reason is required for stock adjustments.'); return }
      try {
        const delta = row.Mode === 'Reconcile' ? q - Number(p.Stock) : q
        await recordInventoryAdjustment(p.id, delta, row.Reason.trim())
        setDb(d => ({ ...d, Products: d.Products.map(pp => pp.id === p.id ? { ...pp, Stock: String(next) } : pp) }))
        record(row.Mode === 'Reconcile' ? 'Stock reconciled' : 'Stock adjusted', `${p.Name}: ${p.Stock} → ${next} · ${row.Reason.trim()}`, 'Stock')
        close()
        return
      } catch (err) {
        setError('Failed to adjust stock on the server.')
        return
      }
    }
    const fields = schemas[table].filter(k => !['Feedback', 'Follow-up', 'Follow-up Status', 'Description'].includes(k))
    if (fields.some(k => !row[k]?.trim()) || fields.some(k => numeric.includes(k) && (!Number.isFinite(Number(row[k])) || Number(row[k]) < 0)) || ['Stock', 'Quantity'].some(k => fields.includes(k) && !Number.isSafeInteger(Number(row[k]))) || Number(row.Quantity) === 0 || Number(row['Loyalty %']) > 100) { setError('Complete required fields with valid values. Use whole stock quantities and loyalty discounts of 0–100%.'); return }
    const unique = table === 'Products' ? 'SKU' : table === 'Employees' ? 'Username' : table === 'Categories' ? 'Name' : ''
    if (unique && db[table].some(r => r.id !== row.id && r[unique].toLowerCase() === row[unique].toLowerCase())) { setError(`${unique} is already in use.`); return }
    if (table === 'Employees' && row.id === user && row.Role !== role) { setError('You cannot change your own role.'); return }
    if (table === 'Categories') {
      const old = (db.Categories || []).find(r => r.id === row.id)
      if (old && old.Name !== row.Name) {
        setDb(d => ({ ...d, Products: d.Products.map(p => p.Category === old.Name ? { ...p, Category: row.Name } : p) }))
      }
    }
    if (table === 'Customers' && row.Phone?.trim() && (db.Customers || []).some(r => r.id !== row.id && r.Phone?.trim().toLowerCase() === row.Phone.trim().toLowerCase())) { setError('Phone number is already in use.'); return }
    if (table === 'Customers') {
      const old = (db.Customers || []).find(r => r.id === row.id)
      const followupChanged = !old || old['Follow-up'] !== row['Follow-up'] || old['Follow-up Status'] !== row['Follow-up Status']
      if (followupChanged && !['Administrator', 'Manager'].includes(role)) { setError('Only managers can manage customer follow-ups.'); return }
    }
    try {
      await put(table, row)
      record(`${table === 'Purchases' ? 'Purchase order' : table === 'Categories' ? 'Category' : table.slice(0, -1)} saved`, row.Name || row.Supplier)
      close()
    } catch {
      // put already sets error
    }
  }

  const openEdit = (table: string, row?: Row) => { setEdit({ table, row: row || { id: crypto.randomUUID(), Status: table === 'Purchases' ? 'Pending' : 'Active', ...(table === 'Purchases' ? { Received: '0' } : {}), ...(table === 'Products' ? { Unit: 'piece' } : {}), ...(table === 'Inventory' ? { Mode: 'Adjust' } : {}) } }); show() }
  const ask = (text: string, run: () => void) => { setConfirm({ text, run }); show() }
  const match = (r: Row) => Object.entries(r).some(([k, v]) => k !== 'Password' && v.toLowerCase().includes(search.toLowerCase()))
  const salesTable = (rows: Sale[]) => table(['Transaction', 'Customer', 'Payment', 'Amount', 'Status', 'Actions'], rows.map(s => [<b>{s.id}</b>, s.customer, s.method, <b>{money(s.total)}</b>, <span className={badge}>{s.status || 'Completed'}</span>, <div className="flex gap-2"><button className={control} onClick={() => { setReceipt(s); show() }}>Details</button></div>]))
  function table(headers: string[], rows: React.ReactNode[][]) { return <div className="overflow-x-auto"><table className="w-full whitespace-nowrap text-left text-sm"><thead className="bg-[#f5f8f5] text-[#516359]"><tr>{headers.map(h => <th key={h} className="px-5 py-3 font-medium">{h}</th>)}</tr></thead><tbody>{rows.map((r, i) => <tr key={i} className="border-t border-[#edf0ed]">{r.map((c, j) => <td key={j} className="px-5 py-3">{c}</td>)}</tr>)}{!rows.length && <tr><td colSpan={headers.length} className="p-5 text-[#526358]">No matching records.</td></tr>}</tbody></table></div> }
  function chart() { return <div className="p-5 text-sm text-[#526359]">Chart unavailable.</div> }
  function payments() {
    const colors = ['#2e7d32', '#73a86b', '#b0cfa6', '#dfeadb']; let sum = 0
    const portions = methods.map((m, i) => { const value = viewSales.reduce((n, s) => n + (s.payments?.filter(p => p.method === m).reduce((a, p) => a + p.amount, 0) || (s.method === m ? s.total : 0)), 0), start = sum; sum += revenue ? value / revenue * 100 : 0; return { m, value, start, end: sum, color: colors[i] } })
    return <div className={`${panel} p-5`}><h2 className="font-bold">Payment breakdown</h2><p className="mt-1 text-sm text-[#526358]">Revenue by payment method</p><div className="mx-auto my-4 grid size-31 place-items-center rounded-full" style={{ background: revenue ? `conic-gradient(${portions.map(p => `${p.color} ${p.start}% ${p.end}%`).join(',')})` : '#e5eee5' }}><div className="grid size-24 content-center rounded-full bg-white text-center"><span className="text-lg font-bold">{viewSales.length}</span><span className="text-xs text-[#526358]">Transactions</span></div></div><div className="grid gap-2">{portions.map(p => <div key={p.m} className="flex justify-between gap-2 text-sm"><span className="flex items-center gap-2"><i className="size-2.5 rounded-full" style={{ background: p.color }} />{p.m}</span><b>{revenue ? Math.round(p.value / revenue * 100) : 0}%</b></div>)}</div></div>
  }
  const stockRows = (rows: Row[]) => table(['Product', 'SKU', 'Category', 'Unit', 'On hand', 'Status'], rows.map(p => [p.Name, p.SKU, p.Category, p.Unit || 'piece', p.Stock, <span className={Number(p.Stock) <= 5 ? 'rounded-full bg-amber-100 px-2 py-1 text-xs font-semibold text-amber-900' : badge}>{Number(p.Stock) <= 5 ? 'Low stock' : 'In stock'}</span>]))
  const input = (key: string, value: string, change: (v: string) => void, options?: [string, string][]) => <label key={key} className="grid gap-1.5 text-sm font-medium">{key}{options ? <select className={control} value={value} onChange={e => change(e.target.value)}><option value="">Select {key.toLowerCase()}</option>{options.map(([v, l]) => <option key={v} value={v}>{l}</option>)}</select> : <input className={control} type={numeric.includes(key) ? 'number' : key.toLowerCase().includes('password') ? 'password' : key === 'Email' ? 'email' : key === 'Follow-up' ? 'date' : 'text'} value={value} onChange={e => change(e.target.value)} />}</label>
  const options = (k: string): [string, string][] | undefined =>
    k === 'Role' ? roles.map(r => [r, r]) :
    k === 'Mode' ? [['Adjust', 'Adjust by quantity (+/−)'], ['Reconcile', 'Set counted quantity']] :
    k === 'Product' ? (db.Products || []).filter(p => p.Status === 'Active').map(p => [p.id, p.Name]) :
    k === 'Category' ? (db.Categories || []).map(c => [c.Name, c.Name]) :
    k === 'Supplier' ? (db.Suppliers || []).map(s => [s.Name, s.Name]) :
    k === 'Follow-up Status' ? [['Pending', 'Pending'], ['In Progress', 'In Progress'], ['Completed', 'Completed'], ['Cancelled', 'Cancelled']] :
    k === 'Unit' ? [['piece', 'piece'], ['kg', 'kg'], ['litre', 'litre'], ['box', 'box'], ['pack', 'pack']] : undefined

  if (!isAuthenticated) return <LoginPage onLogout={() => { logout(); navigate('/login', { replace: true }); setUser(''); setSearch(''); setFilter('All'); setCart({}); setCustomer(''); setDiscount(0); setLoyaltyDiscountId(undefined); setReference(''); setPaymentEntries([]); setEditingDraftId(''); setError(''); setMobile(false) }} />
  const descriptions: Record<string, string> = { 'POS / Sales': 'Build a cart and complete a sale.', Products: 'Manage your store catalog, pricing and availability.', Inventory: 'Monitor stock levels, reconcile counts and track movements.', Reports: 'Review sales, payment performance and current stock.', Purchases: 'Create purchase orders and receive supplier stock.', Customers: 'Manage customer relationships and loyalty discounts.', Settings: 'Manage your profile and password.' }
  const app: AppApi = {
    db,
    setDb,
    sales,
    setSales,
    user,
    setUser,
    page,
    setPage,
    search,
    setSearch,
    filter,
    setFilter,
    mobile,
    setMobile,
    range,
    setRange,
    from,
    setFrom,
    to,
    setTo,
    notice,
    setNotice,
    error,
    setError,
    logs,
    setLogs,
    cart,
    setCart,
    customer,
    setCustomer,
    discount,
    setDiscount,
    loyaltyDiscountId,
    setLoyaltyDiscountId,
    loyaltyDiscounts,
    setLoyaltyDiscounts,
    method,
    setMethod,
    paymentEntries,
    setPaymentEntries,
    reference,
    setReference,
    editingDraftId,
    setEditingDraftId,
    paymentAmount,
    setPaymentAmount,
    receipt,
    setReceipt,
    edit,
    setEdit,
    confirm,
    setConfirm,
    profile,
    setProfile,
    history,
    setHistory,
    alerts,
    setAlerts,
    dialog,
    account,
    role,
    allowed: allowed,
    navigate: navigateWithCheck,
    show,
    close,
    record,
    put,
    low,
    viewSales,
    revenue,
    selected,
    items,
    subtotal,
    total,
    checkout,
    saveDraft,
    reopenDraft,
    save,
    openEdit,
    ask,
    match,
    salesTable,
    table,
    chart,
    payments,
    stockRows,
    input,
    options,
    panel,
    control,
    primary,
    badge,
    numeric,
    schemas,
    methods,
    roles,
    groups,
    money,
    day,
    descriptions,
    dataLoaded,
    setDataLoaded,
    dataLoading,
    setDataLoading,
    refreshPurchaseOrders,
  }
  return <div className="min-h-screen bg-[#f7f9f6] text-[#172d22]"> 
  <Sidebar mobile={mobile} setMobile={setMobile} page={page} role={role} account={account!} allowed={allowed} navigate={navigateWithCheck} onLogout={() => { logout(); setUser(''); setSearch(''); setFilter('All'); setCart({}); setCustomer(''); setDiscount(0); setLoyaltyDiscountId(undefined); setReference(''); setPaymentEntries([]); setEditingDraftId(''); setError(''); setMobile(false) }} />
    <div className="lg:pl-61">
      <Header page={page} mobile={mobile} setMobile={setMobile} lowCount={low.length} onAlerts={() => { setAlerts(true) }} onShow={show} />
      <main className="mx-auto max-w-[1600px] p-4 sm:p-7 print:hidden">
        {dataLoading && !dataLoaded && <div className="mb-5 p-10 text-center"><div className="animate-spin rounded-full h-12 w-12 border-b-2 border-[#2e7d32] mx-auto mb-4"></div><p className="text-sm text-[#526358]">Loading data from server…</p></div>}
        <div className="mb-5 flex flex-wrap items-end justify-between gap-3"><div><div className="mb-2 text-xs font-bold tracking-[.16em] text-[#386448]">{page === 'Dashboard' ? 'STORE OVERVIEW' : 'SCMS WORKSPACE'}</div><h1 className="text-[28px] font-bold leading-tight tracking-tight sm:text-[32px]">{page === 'Dashboard' ? `Welcome back, ${account!.Name.split(' ')[0]}` : page}</h1><p className="mt-2 text-sm text-[#526358]">{page === 'Dashboard' ? "Here's what's happening at your store today." : descriptions[page] || `Manage ${page.toLowerCase()} for your store.`}</p></div>
        {page === 'Dashboard' && <label className={`${control} flex items-center gap-2`}><Icon name="calendar" size={16} /><select aria-label="Dashboard date range" value={range} onChange={e => setRange(Number(e.target.value))}><option value={7}>Last 7 days</option><option value={14}>Last 14 days</option><option value={1}>Today</option></select></label>} 
        {schemas[page] && !(page === 'Customers' && role === 'Cashier') && <button className={primary} onClick={() => openEdit(page)}>+ {page === 'Purchases' ? 'New purchase order' : `Add ${page === 'Categories' ? 'category' : page.slice(0, -1).toLowerCase()}`}</button>}
        {page === 'Inventory' && <button className={primary} onClick={() => openEdit('Inventory')}>Adjust stock</button>}
      </div>
  </main>
    </div>
  <dialog ref={dialog} onCancel={e => { e.preventDefault(); close() }} className="m-auto max-h-[90dvh] w-[min(94vw,620px)] overflow-auto rounded-xl bg-white p-5 text-[#172d22] shadow-xl backdrop:bg-[#142b20]/55 print:static print:max-h-none print:shadow-none" aria-labelledby="dialog-heading">
    <div className="mb-4 flex items-center justify-between gap-2"><h2 id="dialog-heading" className="text-xl font-bold">{edit ? edit.table === 'Inventory' ? 'Stock adjustment' : `Manage ${edit.table.toLowerCase()}` : confirm ? 'Confirm action' : receipt ? 'Sales receipt' : profile ? 'Profile settings' : history ? `${history.Name} · Purchase history` : 'Stock notifications'}</h2><button aria-label="Close dialog" className={`${control} print:hidden`} onClick={close}>×</button></div>
    {edit?.table === 'Inventory' && edit.row.Mode === 'Reconcile' && (() => { const p = (db.Products || []).find(x => x.id === edit.row.Product); const recorded = Number(p?.Stock || 0); const physical = Number(edit.row.Quantity || 0); const discrepancy = physical - recorded; return <div className="mb-3 grid gap-1 rounded-lg border border-[#e2e9e2] bg-[#f5f8f5] p-3 text-sm"><p>Recorded stock: <b>{recorded}</b></p><p>Physical count: <b>{physical}</b></p><p className={discrepancy > 0 ? 'font-semibold text-green-700' : discrepancy < 0 ? 'font-semibold text-red-700' : ''}>Discrepancy: <b>{discrepancy > 0 ? '+' : ''}{discrepancy}</b></p></div> })()}
    {edit && <form className="grid gap-3" onSubmit={e => { e.preventDefault(); save() }}>{(edit.table === 'Inventory' ? ['Mode', 'Product', 'Quantity', 'Reason'] : schemas[edit.table]).map(k => input(k, edit.row[k] || '', v => setEdit({ ...edit, row: { ...edit.row, [k]: v } }), options(k)))}<button className={primary}>Save changes</button></form>}
    {confirm && <><p className="mb-4 text-sm">{confirm.text}</p><div className="flex justify-end gap-2"><button className={control} onClick={close}>Cancel</button><button className={primary} onClick={confirm.run}>Confirm</button></div></>}
    {receipt && <div className="grid gap-3 text-sm"><b>SCMS</b><p>{receipt.id}</p><p>{receipt.customer}</p><strong>Total: {money(receipt.total)}</strong></div>}
    {profile && <form className="grid gap-3" onSubmit={async (e) => { e.preventDefault(); if (!profile.Name.trim()) { setError('Enter a name.'); return } if ((profile['Current password'] || '') !== account!.Password) { setError('Current password is incorrect.'); return } if (profile.Password && (profile.Password.length < 8 || profile.Password !== profile['Confirm password'])) { setError('Use at least 8 characters and make sure the new passwords match.'); return } try { await put('Employees', { ...account!, Name: profile.Name.trim(), Password: profile.Password || account!.Password }); record('Profile updated', profile.Name, 'General', 'Employee'); close() } catch { setError('Failed to update profile on the server.'); } }}>{['Name', 'Current password', 'Password', 'Confirm password'].map(k => input(k, profile[k] || '', v => setProfile({ ...profile, [k]: v })))}<p className="text-sm">Leave the new password blank to keep your current password.</p><button className={primary}>Save profile</button></form>}
    {history && salesTable(sales.filter(s => s.customer === history.Name))}
    {error && <p role="alert" className="mt-3 text-sm text-red-800">{error}</p>}
  </dialog>
</div>
}
export default App
