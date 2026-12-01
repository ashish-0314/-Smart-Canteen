/**
 * Unified end-to-end verification suite for Smart Canteen (Phases 2-10).
 *
 * Usage:
 *   dotnet build SmartCanteen.slnx -c Release
 *   node scripts/verify-e2e.mjs
 *
 * Uses an isolated temporary SQL Server LocalDB database and cleans it up automatically.
 */
import { spawn } from 'node:child_process'
import { createRequire } from 'node:module'
import crypto from 'node:crypto'
import path from 'node:path'
import { fileURLToPath } from 'node:url'

const __dirname = path.dirname(fileURLToPath(import.meta.url))
const repoRoot = path.resolve(__dirname, '..')
const require = createRequire(path.join(repoRoot, 'frontend', 'package.json'))
const signalR = require('@microsoft/signalr')

const apiDll = path.join(repoRoot, 'src', 'SmartCanteen.API', 'bin', 'Release', 'net10.0', 'SmartCanteen.API.dll')
const baseUrl = 'http://127.0.0.1:5094'
const dbName = `SmartCanteen_E2E_${crypto.randomBytes(4).toString('hex')}`

const env = {
  ...process.env,
  ASPNETCORE_URLS: baseUrl,
  ASPNETCORE_ENVIRONMENT: 'Development',
  ConnectionStrings__DefaultConnection: `Server=(localdb)\\MSSQLLocalDB;Database=${dbName};Trusted_Connection=True;TrustServerCertificate=True`,
  Jwt__SigningKey: 'SmartCanteenE2ESigningKeyAtLeast32CharsLong!',
  Jwt__Issuer: 'SmartCanteen.API',
  Jwt__Audience: 'SmartCanteen.Web',
  Jwt__AccessTokenMinutes: '60',
  Security__QrTokenPepper: 'SmartCanteenE2EQrPepperSecret123!',
  Cors__AllowedOrigins__0: 'http://localhost:5173',
  DatabaseMigrations__ApplyOnStartup: 'true',
  BootstrapAdmin__Enabled: 'true',
  BootstrapAdmin__FullName: 'E2E Admin',
  BootstrapAdmin__Email: 'admin@e2e.local',
  BootstrapAdmin__Password: 'AdminPassword123!',
}

const proc = spawn('dotnet', [apiDll], { env, stdio: ['ignore', 'pipe', 'pipe'] })
let stderrBuf = ''
proc.stderr.on('data', (chunk) => { stderrBuf += chunk.toString() })

let passed = 0
function assertEq(label, actual, expected) {
  if (actual !== expected) {
    throw new Error(`ASSERTION FAILED [${label}]: expected '${expected}', got '${actual}'`)
  }
  passed += 1
  console.log(`PASS [${passed}]: ${label}`)
}

async function api(method, reqPath, { token, guestToken, body } = {}) {
  const headers = {}
  if (token) headers.Authorization = `Bearer ${token}`
  if (guestToken) headers['X-Guest-Order-Token'] = guestToken
  if (body !== undefined) headers['Content-Type'] = 'application/json'
  const res = await fetch(`${baseUrl}${reqPath}`, {
    method,
    headers,
    body: body !== undefined ? JSON.stringify(body) : undefined,
  })
  const text = await res.text()
  let data = null
  try { data = text ? JSON.parse(text) : null } catch { data = text }
  return { status: res.status, data }
}

async function waitForHealth() {
  for (let i = 0; i < 40; i++) {
    if (proc.exitCode !== null) throw new Error(`API exited early (${proc.exitCode}): ${stderrBuf}`)
    try {
      const res = await api('GET', '/health')
      if (res.status === 200) return
    } catch {}
    await new Promise((r) => setTimeout(r, 500))
  }
  throw new Error(`API did not become healthy. Stderr: ${stderrBuf}`)
}

function waitForEvent(events, predicate, timeoutMs = 5000) {
  const existing = events.find(predicate)
  if (existing) return Promise.resolve(existing)
  return new Promise((resolve, reject) => {
    const start = Date.now()
    const timer = setInterval(() => {
      const found = events.find(predicate)
      if (found) {
        clearInterval(timer)
        resolve(found)
      } else if (Date.now() - start > timeoutMs) {
        clearInterval(timer)
        reject(new Error('Timed out waiting for SignalR event'))
      }
    }, 50)
  })
}

const connections = []
async function connectHub(token = '') {
  const conn = new signalR.HubConnectionBuilder()
    .withUrl(`${baseUrl}/hubs/orders`, { accessTokenFactory: () => token })
    .configureLogging(signalR.LogLevel.Error)
    .build()
  await conn.start()
  connections.push(conn)
  return conn
}

try {
  await waitForHealth()
  assertEq('Health check returns 200', (await api('GET', '/health')).status, 200)

  // Auth & Staff provisioning
  const adminToken = (await api('POST', '/api/auth/login', { body: { email: 'admin@e2e.local', password: 'AdminPassword123!' } })).data.accessToken
  assertEq('Admin login succeeds', Boolean(adminToken), true)
  assertEq('Kitchen staff created', (await api('POST', '/api/admin/users', { token: adminToken, body: { fullName: 'Chef K', email: 'kitchen@e2e.local', password: 'KitchenPassword1!', role: 'KitchenStaff' } })).status, 201)
  assertEq('Canteen staff created', (await api('POST', '/api/admin/users', { token: adminToken, body: { fullName: 'Counter C', email: 'staff@e2e.local', password: 'StaffPassword1!', role: 'CanteenStaff' } })).status, 201)
  const kitchenToken = (await api('POST', '/api/auth/login', { body: { email: 'kitchen@e2e.local', password: 'KitchenPassword1!' } })).data.accessToken
  const staffToken = (await api('POST', '/api/auth/login', { body: { email: 'staff@e2e.local', password: 'StaffPassword1!' } })).data.accessToken
  const custAToken = (await api('POST', '/api/auth/register', { body: { fullName: 'Student A', email: 'a@e2e.local', password: 'StudentPassword1!' } })).data.accessToken
  const custBToken = (await api('POST', '/api/auth/register', { body: { fullName: 'Student B', email: 'b@e2e.local', password: 'StudentPassword1!' } })).data.accessToken
  assertEq('Customer blocked from admin users (403)', (await api('GET', '/api/admin/users', { token: custAToken })).status, 403)

  // Menu
  const cat = await api('POST', '/api/admin/menu/categories', { token: adminToken, body: { categoryName: 'Meals', isActive: true } })
  const item = await api('POST', '/api/admin/menu/items', { token: adminToken, body: { categoryId: cat.data.categoryId, name: 'Veg Thali', price: 120, preparationTimeMinutes: 10, isAvailable: true, isActive: true } })
  const foodId = item.data.foodItemId
  assertEq('Public menu lists created item', (await api('GET', '/api/menu/items')).data.length, 1)

  // Tables & QR
  const table = await api('POST', '/api/admin/tables', { token: adminToken, body: { tableNumber: 'T-1', capacity: 4, isActive: true } })
  const tableSess = (await api('POST', '/api/table-sessions/resolve', { body: { token: table.data.qrToken } })).data.tableSessionToken
  assertEq('Invalid QR rejected (404)', (await api('POST', '/api/table-sessions/resolve', { body: { token: 'bad-token-0000000000000000' } })).status, 404)

  // Concurrent pickup queue (6 simultaneous orders)
  const batch = await Promise.all(
    Array.from({ length: 6 }, () =>
      api('POST', '/api/orders', { token: custAToken, body: { orderType: 'Takeaway', items: [{ foodItemId: foodId, quantity: 1 }] } })
    )
  )
  assertEq('6 concurrent pickup orders succeed', batch.every((r) => r.status === 201), true)
  assertEq('All 6 pickup queue tokens unique', new Set(batch.map((r) => r.data.queueToken)).size, 6)

  // Guest DineIn + SignalR isolation
  const kitchenConn = await connectHub(kitchenToken)
  const custAConn = await connectHub(custAToken)
  const custBConn = await connectHub(custBToken)
  const guestConn = await connectHub()

  const kitchenEvents = []
  const custAEvents = []
  const custBEvents = []
  const guestEvents = []
  kitchenConn.on('OrderCreated', (p) => { kitchenEvents.push(p) })
  custAConn.on('OrderStatusChanged', (p) => { custAEvents.push(p) })
  custBConn.on('OrderStatusChanged', (p) => { custBEvents.push(p) })
  guestConn.on('OrderStatusChanged', (p) => { guestEvents.push(p) })

  const guestOrder = (await api('POST', '/api/orders', {
    body: { orderType: 'DineIn', tableSessionToken: tableSess, guestName: 'Guest One', items: [{ foodItemId: foodId, quantity: 1 }] },
  })).data
  assertEq('DineIn excluded from pickup queue', guestOrder.queueToken, null)
  await waitForEvent(kitchenEvents, (e) => e.orderId === guestOrder.orderId)
  assertEq('Kitchen received live OrderCreated for DineIn', true, true)

  await guestConn.invoke('JoinGuestOrder', guestOrder.orderId, guestOrder.guestAccessToken)
  await api('PUT', `/api/orders/${guestOrder.orderId}/status`, { token: kitchenToken, body: { status: 'Accepted' } })
  await api('PUT', `/api/orders/${guestOrder.orderId}/status`, { token: kitchenToken, body: { status: 'Preparing' } })
  await api('PUT', `/api/orders/${guestOrder.orderId}/status`, { token: kitchenToken, body: { status: 'Ready' } })
  await waitForEvent(guestEvents, (e) => e.orderId === guestOrder.orderId && e.orderStatus === 'Ready')
  assertEq('Guest received live Ready update over SignalR', true, true)
  assertEq('DineIn Ready->Collected rejected (409)', (await api('PUT', `/api/orders/${guestOrder.orderId}/status`, { token: staffToken, body: { status: 'Collected' } })).status, 409)
  assertEq('DineIn Ready->Served succeeds (200)', (await api('PUT', `/api/orders/${guestOrder.orderId}/status`, { token: staffToken, body: { status: 'Served' } })).status, 200)

  // Order status + signed mock payment + notifications + reviews + analytics
  const firstPickup = batch.find((r) => r.data.queueToken === 'Q-001').data
  await api('PUT', `/api/orders/${firstPickup.orderId}/status`, { token: kitchenToken, body: { status: 'Accepted' } })
  await waitForEvent(custAEvents, (e) => e.orderId === firstPickup.orderId && e.orderStatus === 'Accepted')
  assertEq('Customer A received live OrderStatusChanged', true, true)
  assertEq('Customer B received 0 events for Customer A', custBEvents.length, 0)

  const intent = (await api('POST', '/api/payments/create', { token: custAToken, body: { orderId: firstPickup.orderId } })).data
  assertEq('Tampered payment signature rejected (400)', (await api('POST', '/api/payments/verify', {
    token: custAToken,
    body: { paymentId: intent.payment.paymentId, providerOrderId: intent.payment.providerOrderId, outcome: 'Paid', signature: 'tampered' },
  })).status, 400)
  assertEq('Signed mock payment verified (200)', (await api('POST', '/api/payments/verify', {
    token: custAToken,
    body: { paymentId: intent.payment.paymentId, providerOrderId: intent.payment.providerOrderId, outcome: 'Paid', signature: intent.mockApproveSignature },
  })).status, 200)

  assertEq('Notifications recorded for Customer A', (await api('GET', '/api/notifications', { token: custAToken })).data.unreadCount >= 1, true)
  assertEq('Customer A submits review (200)', (await api('POST', '/api/reviews', { token: custAToken, body: { foodItemId: foodId, rating: 5, comment: 'Great!' } })).status, 200)
  const analytics = await api('GET', '/api/admin/analytics?days=7', { token: adminToken })
  assertEq('Admin analytics returns 7-day series & 7 total orders', `${analytics.status}/${analytics.data.dailySales.length}/${analytics.data.totalOrders}`, '200/7/7')

  // QR rotation invalidates old token
  await api('POST', `/api/admin/tables/${table.data.table.tableId}/rotate-qr`, { token: adminToken })
  assertEq('Old QR invalidated after rotation (404)', (await api('POST', '/api/table-sessions/resolve', { body: { token: table.data.qrToken } })).status, 404)

  console.log(`\nALL ${passed} UNIFIED E2E CHECKS PASSED!`)
} finally {
  for (const conn of connections) {
    try { await conn.stop() } catch {}
  }
  if (proc.exitCode === null) proc.kill('SIGKILL')
  await new Promise((resolve) => {
    const cleanup = spawn('sqlcmd', [
      '-S', '(localdb)\\MSSQLLocalDB',
      '-Q', `IF DB_ID(N'${dbName}') IS NOT NULL BEGIN ALTER DATABASE [${dbName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [${dbName}]; END`,
    ], { stdio: 'ignore' })
    cleanup.on('exit', resolve)
    cleanup.on('error', resolve)
  })
}
