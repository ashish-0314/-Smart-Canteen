import { createContext, useCallback, useContext, useMemo, useState } from 'react'

const TableSessionContext = createContext(null)
const storageKey = 'smart-canteen-table-session'

function readTableSession() {
  try {
    const parsed = JSON.parse(sessionStorage.getItem(storageKey))
    if (!parsed?.tableSessionToken || !parsed?.expiresAt) return null
    if (new Date(parsed.expiresAt).getTime() <= Date.now()) {
      sessionStorage.removeItem(storageKey)
      return null
    }
    return parsed
  } catch {
    sessionStorage.removeItem(storageKey)
    return null
  }
}

export function TableSessionProvider({ children }) {
  const [tableSession, setState] = useState(readTableSession)

  const setTableSession = useCallback((nextSession) => {
    if (nextSession) sessionStorage.setItem(storageKey, JSON.stringify(nextSession))
    else sessionStorage.removeItem(storageKey)
    setState(nextSession)
  }, [])

  const clearTableSession = useCallback(() => setTableSession(null), [setTableSession])

  const value = useMemo(() => ({
    tableSession,
    setTableSession,
    clearTableSession,
  }), [tableSession, setTableSession, clearTableSession])

  return <TableSessionContext.Provider value={value}>{children}</TableSessionContext.Provider>
}

export function useTableSession() {
  const context = useContext(TableSessionContext)
  if (!context) throw new Error('useTableSession must be used inside TableSessionProvider')
  return context
}
