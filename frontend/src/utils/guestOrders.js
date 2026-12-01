const storageKey = 'smart-canteen-guest-orders'

function readMap() {
  try {
    const parsed = JSON.parse(sessionStorage.getItem(storageKey))
    return parsed && typeof parsed === 'object' ? parsed : {}
  } catch {
    return {}
  }
}

export function saveGuestOrderToken(orderId, orderNumber, token) {
  if (!orderId || !token) return
  const map = readMap()
  map[orderId] = { orderId, orderNumber, token, savedAt: new Date().toISOString() }
  sessionStorage.setItem(storageKey, JSON.stringify(map))
}

export function getGuestOrderToken(orderId) {
  if (!orderId) return null
  return readMap()[orderId]?.token ?? null
}

export function listGuestOrders() {
  return Object.values(readMap()).sort((a, b) => (b.savedAt || '').localeCompare(a.savedAt || ''))
}
